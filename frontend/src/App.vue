<script setup>
import { computed, onMounted, ref } from "vue";
import { api, fullName } from "./api";

const user = ref(null);
const page = ref("projects");
const busy = ref(false);
const error = ref("");
const notice = ref("");
const login = ref({ email: "director@cibers.local", password: "ChangeMe123!" });
const projects = ref([]);
const employees = ref([]);
const tasks = ref([]);
const filters = ref({ priority: "", sortBy: "startDate", descending: false });
const taskFilters = ref({
  projectId: "",
  assigneeId: "",
  status: "",
  sortBy: "priority",
  descending: true
});
const showWizard = ref(false);
const showProject = ref(false);
const showEmployee = ref(false);
const showTask = ref(false);
const selectedProject = ref(null);
const selectedEmployee = ref(null);
const selectedTask = ref(null);
const projectEmployees = ref([]);
const taskEmployees = ref([]);
const employeeToAdd = ref("");
const wizardEmployeeQuery = ref("");
const wizardEmployeeResults = ref([]);
const wizardEmployeeLoading = ref(false);
const editProjectForm = ref({});
const wizardStep = ref(1);
const selectedPerformers = ref([]);
const files = ref([]);
const taskForm = ref({
  name: "", projectId: "", assigneeId: "", comment: "", priority: 0
});
const employeeForm = ref({
  name: "", surname: "", middleName: "", email: ""
});
const editEmployeeForm = ref({});
const editTaskForm = ref({});
const accountForm = ref({
  email: "", password: "", role: "Employee"
});
const projectForm = ref({
  name: "", customerName: "", performerName: "", priority: 0,
  startDate: "", endDate: "", managerId: ""
});
let employeeSearchTimer;

const isDirector = computed(() => user.value?.roles.includes("Director"));
const canManageTasks = computed(() =>
  user.value?.roles.some(role => role === "Director" || role === "ProjectManager")
);
const canManageSelectedProject = computed(() =>
  isDirector.value ||
  user.value?.roles.includes("ProjectManager") &&
  selectedProject.value?.managerId === user.value?.employeeId
);

function flash(message) {
  notice.value = message;
  setTimeout(() => notice.value = "", 2500);
}

async function run(action) {
  busy.value = true;
  error.value = "";
  try {
    return await action();
  } catch (exception) {
    error.value = exception.message;
  } finally {
    busy.value = false;
  }
}

async function signIn() {
  await run(async () => {
    user.value = await api("/auth/login", {
      method: "POST",
      body: JSON.stringify(login.value)
    });
    await loadAll();
  });
}

async function signOut() {
  await api("/auth/logout", { method: "POST" });
  user.value = null;
}

async function loadAll() {
  await Promise.all([loadProjects(), loadEmployees(), loadTasks()]);
}

async function loadProjects() {
  const query = new URLSearchParams();
  if (filters.value.priority !== "") query.set("priority", filters.value.priority);
  query.set("sortBy", filters.value.sortBy);
  query.set("descending", filters.value.descending);
  projects.value = await api(`/projects?${query}`);
}

async function loadEmployees() {
  employees.value = await api("/employees");
}

function searchWizardEmployees() {
  clearTimeout(employeeSearchTimer);
  employeeSearchTimer = setTimeout(async () => {
    wizardEmployeeLoading.value = true;
    try {
      const query = encodeURIComponent(wizardEmployeeQuery.value.trim());
      wizardEmployeeResults.value = await api(
        `/employees/search?query=${query}&limit=20`
      );
    } catch (exception) {
      error.value = exception.message;
    } finally {
      wizardEmployeeLoading.value = false;
    }
  }, 250);
}

function selectManager(employee) {
  projectForm.value.managerId = employee.id;
  wizardEmployeeQuery.value = fullName(employee);
  wizardEmployeeResults.value = [];
}

function togglePerformer(employee) {
  const index = selectedPerformers.value.indexOf(employee.id);
  if (index === -1) {
    selectedPerformers.value.push(employee.id);
  } else {
    selectedPerformers.value.splice(index, 1);
  }
}

function advanceWizard() {
  if (wizardStep.value === 3) {
    wizardEmployeeQuery.value = "";
    wizardEmployeeResults.value = [];
  }
  wizardStep.value++;
}

async function loadTasks() {
  const query = new URLSearchParams();
  Object.entries(taskFilters.value).forEach(([key, value]) => {
    if (value !== "") query.set(key, value);
  });
  tasks.value = await api(`/tasks?${query}`);
}

function openWizard() {
  projectForm.value = {
    name: "", customerName: "", performerName: "", priority: 0,
    startDate: "", endDate: "", managerId: ""
  };
  selectedPerformers.value = [];
  files.value = [];
  wizardEmployeeQuery.value = "";
  wizardEmployeeResults.value = [];
  wizardStep.value = 1;
  showWizard.value = true;
}

async function createProject() {
  await run(async () => {
    const project = await api("/projects", {
      method: "POST",
      body: JSON.stringify({
        ...projectForm.value,
        priority: Number(projectForm.value.priority),
        managerId: Number(projectForm.value.managerId)
      })
    });

    await Promise.all(selectedPerformers.value.map(employeeId =>
      api(`/projects/${project.id}/employees/${employeeId}`, { method: "POST" })
    ));

    await Promise.all(files.value.map(file => {
      const data = new FormData();
      data.append("file", file);
      return api(`/projects/${project.id}/documents`, {
        method: "POST",
        body: data
      });
    }));

    showWizard.value = false;
    await loadProjects();
    flash("Проект создан");
  });
}

async function openProject(project) {
  await run(async () => {
    selectedProject.value = await api(`/projects/${project.id}`);
    projectEmployees.value = await api(`/projects/${project.id}/employees`);
    editProjectForm.value = { ...selectedProject.value };
    employeeToAdd.value = "";
    showProject.value = true;
  });
}

async function saveProject() {
  await run(async () => {
    selectedProject.value = await api(
      `/projects/${selectedProject.value.id}`,
      {
        method: "PUT",
        body: JSON.stringify({
          ...editProjectForm.value,
          priority: Number(editProjectForm.value.priority),
          managerId: Number(editProjectForm.value.managerId)
        })
      }
    );
    editProjectForm.value = { ...selectedProject.value };
    await loadProjects();
    flash("Изменения сохранены");
  });
}

async function addProjectEmployee() {
  if (!employeeToAdd.value) return;
  await run(async () => {
    await api(
      `/projects/${selectedProject.value.id}/employees/${employeeToAdd.value}`,
      { method: "POST" }
    );
    projectEmployees.value = await api(
      `/projects/${selectedProject.value.id}/employees`
    );
    employeeToAdd.value = "";
    flash("Участник добавлен");
  });
}

async function removeProjectEmployee(employeeId) {
  await run(async () => {
    await api(
      `/projects/${selectedProject.value.id}/employees/${employeeId}`,
      { method: "DELETE" }
    );
    projectEmployees.value = projectEmployees.value.filter(
      employee => employee.id !== employeeId
    );
  });
}

async function deleteProject() {
  if (!confirm("Удалить проект вместе с задачами и документами?")) return;
  await run(async () => {
    await api(`/projects/${selectedProject.value.id}`, {
      method: "DELETE"
    });
    showProject.value = false;
    await loadProjects();
    flash("Проект удалён");
  });
}

async function createEmployee() {
  await run(async () => {
    await api("/employees", {
      method: "POST",
      body: JSON.stringify(employeeForm.value)
    });
    employeeForm.value = { name: "", surname: "", middleName: "", email: "" };
    await loadEmployees();
    flash("Сотрудник добавлен");
  });
}

async function removeEmployee(id) {
  if (!confirm("Удалить сотрудника?")) return;
  await run(async () => {
    await api(`/employees/${id}`, { method: "DELETE" });
    await loadEmployees();
  });
}

function openEmployee(employee) {
  selectedEmployee.value = employee;
  editEmployeeForm.value = { ...employee };
  accountForm.value = {
    email: employee.email,
    password: "",
    role: "Employee"
  };
  showEmployee.value = true;
}

async function saveEmployee() {
  await run(async () => {
    selectedEmployee.value = await api(
      `/employees/${selectedEmployee.value.id}`,
      {
        method: "PUT",
        body: JSON.stringify(editEmployeeForm.value)
      }
    );
    await loadEmployees();
    showEmployee.value = false;
    flash("Данные сотрудника сохранены");
  });
}

async function deleteSelectedEmployee() {
  if (!confirm("Удалить сотрудника?")) return;
  await run(async () => {
    await api(`/employees/${selectedEmployee.value.id}`, {
      method: "DELETE"
    });
    showEmployee.value = false;
    await loadEmployees();
    flash("Сотрудник удалён");
  });
}

async function createAccount() {
  await run(async () => {
    await api("/users", {
      method: "POST",
      body: JSON.stringify({
        ...accountForm.value,
        employeeId: selectedEmployee.value.id
      })
    });
    accountForm.value.password = "";
    flash("Учётная запись создана");
  });
}

async function resetAccountPassword() {
  await run(async () => {
    await api(
      `/users/by-employee/${selectedEmployee.value.id}/password`,
      {
        method: "PUT",
        body: JSON.stringify({ password: accountForm.value.password })
      }
    );
    accountForm.value.password = "";
    flash("Временный пароль установлен");
  });
}

async function loadTaskEmployees(projectId) {
  taskEmployees.value = projectId
    ? await api(`/projects/${projectId}/employees`)
    : [];
}

async function createTask() {
  await run(async () => {
    await api("/tasks", {
      method: "POST",
      body: JSON.stringify({
        ...taskForm.value,
        projectId: Number(taskForm.value.projectId),
        assigneeId: taskForm.value.assigneeId
          ? Number(taskForm.value.assigneeId)
          : null,
        priority: Number(taskForm.value.priority)
      })
    });
    taskForm.value = {
      name: "", projectId: "", assigneeId: "", comment: "", priority: 0
    };
    await loadTasks();
    flash("Задача создана");
  });
}

async function openTask(task) {
  await run(async () => {
    selectedTask.value = await api(`/tasks/${task.id}`);
    editTaskForm.value = { ...selectedTask.value };
    await loadTaskEmployees(selectedTask.value.projectId);
    showTask.value = true;
  });
}

async function saveTask() {
  await run(async () => {
    selectedTask.value = canManageTasks.value
      ? await api(`/tasks/${selectedTask.value.id}`, {
          method: "PUT",
          body: JSON.stringify({
            name: editTaskForm.value.name,
            assigneeId: editTaskForm.value.assigneeId || null,
            comment: editTaskForm.value.comment || null,
            priority: Number(editTaskForm.value.priority),
            status: editTaskForm.value.status
          })
        })
      : await api(`/tasks/${selectedTask.value.id}/status`, {
          method: "PATCH",
          body: JSON.stringify({ status: editTaskForm.value.status })
        });
    showTask.value = false;
    await loadTasks();
    flash("Задача сохранена");
  });
}

async function deleteTask() {
  if (!confirm("Удалить задачу?")) return;
  await run(async () => {
    await api(`/tasks/${selectedTask.value.id}`, { method: "DELETE" });
    showTask.value = false;
    await loadTasks();
    flash("Задача удалена");
  });
}

async function changeStatus(task, status) {
  await run(async () => {
    await api(`/tasks/${task.id}/status`, {
      method: "PATCH",
      body: JSON.stringify({ status })
    });
    await loadTasks();
  });
}

function projectName(id) {
  return projects.value.find(project => project.id === id)?.name || `#${id}`;
}

function employeeName(id) {
  const employee = employees.value.find(item => item.id === id);
  return employee ? fullName(employee) : "Не назначен";
}

onMounted(async () => {
  window.addEventListener("auth-expired", () => user.value = null);
  try {
    user.value = await api("/auth/me");
    await loadAll();
  } catch {
    user.value = null;
  }
});
</script>

<template>
  <main v-if="!user" class="login-shell">
    <section class="login-card">
      <div class="brand-mark">C</div>
      <p class="eyebrow">CIBERS WORKSPACE</p>
      <h1>Проекты без лишнего шума</h1>
      <p class="muted">Войдите в рабочее пространство команды.</p>
      <form @submit.prevent="signIn" class="stack">
        <label>Email<input v-model="login.email" type="email" required /></label>
        <label>Пароль<input v-model="login.password" type="password" required /></label>
        <button class="primary" :disabled="busy">Войти</button>
      </form>
      <p v-if="error" class="alert">{{ error }}</p>
    </section>
  </main>

  <div v-else class="app-shell">
    <aside>
      <div class="logo"><span>C</span> CIBERS</div>
      <nav>
        <button :class="{ active: page === 'projects' }" @click="page = 'projects'">Проекты</button>
        <button :class="{ active: page === 'tasks' }" @click="page = 'tasks'">Задачи</button>
        <button :class="{ active: page === 'employees' }" @click="page = 'employees'">Сотрудники</button>
      </nav>
      <div class="profile">
        <strong>{{ user.email }}</strong>
        <small>{{ user.roles.join(" · ") }}</small>
        <button class="text-button" @click="signOut">Выйти</button>
      </div>
    </aside>

    <section class="content">
      <header>
        <div>
          <p class="eyebrow">РАБОЧЕЕ ПРОСТРАНСТВО</p>
          <h1>{{ page === "projects" ? "Проекты" : page === "tasks" ? "Задачи" : "Команда" }}</h1>
        </div>
        <button v-if="page === 'projects' && isDirector" class="primary" @click="openWizard">+ Новый проект</button>
      </header>

      <p v-if="error" class="alert">{{ error }}</p>
      <p v-if="notice" class="notice">{{ notice }}</p>

      <template v-if="page === 'projects'">
        <div class="toolbar">
          <select v-model="filters.priority" @change="loadProjects">
            <option value="">Любой приоритет</option>
            <option v-for="priority in [0,1,2,3,4,5]" :key="priority" :value="priority">Приоритет {{ priority }}</option>
          </select>
          <select v-model="filters.sortBy" @change="loadProjects">
            <option value="startDate">По дате старта</option>
            <option value="endDate">По дате окончания</option>
            <option value="priority">По приоритету</option>
            <option value="name">По названию</option>
          </select>
          <label class="check"><input v-model="filters.descending" type="checkbox" @change="loadProjects" /> По убыванию</label>
        </div>
        <div class="grid">
          <article
            v-for="project in projects"
            :key="project.id"
            class="card project-card"
            tabindex="0"
            role="button"
            @click="openProject(project)"
            @keydown.enter="openProject(project)"
          >
            <div class="card-top">
              <span class="badge">P{{ project.priority }}</span>
              <span class="muted">#{{ project.id }}</span>
            </div>
            <h2>{{ project.name }}</h2>
            <p>{{ project.customerName }} → {{ project.performerName }}</p>
            <div class="dates">
              <span>{{ project.startDate }}</span><i></i><span>{{ project.endDate }}</span>
            </div>
            <small>Руководитель: {{ employeeName(project.managerId) }}</small>
          </article>
          <p v-if="!projects.length" class="empty">Проектов пока нет.</p>
        </div>
      </template>

      <template v-if="page === 'employees'">
        <form v-if="isDirector" class="inline-form card" @submit.prevent="createEmployee">
          <input v-model="employeeForm.surname" placeholder="Фамилия" required />
          <input v-model="employeeForm.name" placeholder="Имя" required />
          <input v-model="employeeForm.middleName" placeholder="Отчество" />
          <input v-model="employeeForm.email" type="email" placeholder="Email" required />
          <button class="primary">Добавить</button>
        </form>
        <div class="table-wrap">
          <table>
            <thead><tr><th>Сотрудник</th><th>Email</th><th>ID</th><th></th></tr></thead>
            <tbody>
              <tr
                v-for="employee in employees"
                :key="employee.id"
                class="clickable-row"
                @click="openEmployee(employee)"
              >
                <td><strong>{{ fullName(employee) }}</strong></td>
                <td>{{ employee.email }}</td>
                <td>{{ employee.id }}</td>
                <td>
                  <button
                    v-if="isDirector"
                    class="danger-link"
                    @click.stop="removeEmployee(employee.id)"
                  >
                    Удалить
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </template>

      <template v-if="page === 'tasks'">
        <div class="toolbar task-toolbar">
          <select v-model="taskFilters.projectId" @change="loadTasks">
            <option value="">Все проекты</option>
            <option v-for="project in projects" :key="project.id" :value="project.id">
              {{ project.name }}
            </option>
          </select>
          <select v-model="taskFilters.assigneeId" @change="loadTasks">
            <option value="">Все исполнители</option>
            <option v-for="employee in employees" :key="employee.id" :value="employee.id">
              {{ fullName(employee) }}
            </option>
          </select>
          <select v-model="taskFilters.status" @change="loadTasks">
            <option value="">Все статусы</option>
            <option value="ToDo">К выполнению</option>
            <option value="InProgress">В работе</option>
            <option value="Done">Готово</option>
          </select>
          <select v-model="taskFilters.sortBy" @change="loadTasks">
            <option value="priority">По приоритету</option>
            <option value="name">По названию</option>
            <option value="status">По статусу</option>
            <option value="id">По ID</option>
          </select>
          <label class="check">
            <input
              v-model="taskFilters.descending"
              type="checkbox"
              @change="loadTasks"
            />
            По убыванию
          </label>
        </div>
        <form v-if="canManageTasks" class="task-form card" @submit.prevent="createTask">
          <input v-model="taskForm.name" placeholder="Название задачи" required />
          <select
            v-model="taskForm.projectId"
            required
            @change="taskForm.assigneeId = ''; loadTaskEmployees(taskForm.projectId)"
          >
            <option value="" disabled>Проект</option>
            <option v-for="project in projects" :key="project.id" :value="project.id">{{ project.name }}</option>
          </select>
          <select v-model="taskForm.assigneeId">
            <option value="">Без исполнителя</option>
            <option v-for="employee in taskEmployees" :key="employee.id" :value="employee.id">{{ fullName(employee) }}</option>
          </select>
          <input v-model.number="taskForm.priority" type="number" placeholder="Приоритет" />
          <input v-model="taskForm.comment" placeholder="Комментарий" />
          <button class="primary">Создать задачу</button>
        </form>
        <div class="kanban">
          <section v-for="column in [{key:'ToDo',label:'К выполнению'},{key:'InProgress',label:'В работе'},{key:'Done',label:'Готово'}]" :key="column.key">
            <h3>{{ column.label }} <span>{{ tasks.filter(task => task.status === column.key).length }}</span></h3>
            <article
              v-for="task in tasks.filter(item => item.status === column.key)"
              :key="task.id"
              class="card task-card"
              tabindex="0"
              role="button"
              @click="openTask(task)"
              @keydown.enter="openTask(task)"
            >
              <small>{{ projectName(task.projectId) }} · P{{ task.priority }}</small>
              <h2>{{ task.name }}</h2>
              <p>{{ task.comment || "Без комментария" }}</p>
              <small>{{ employeeName(task.assigneeId) }}</small>
              <select
                :value="task.status"
                @click.stop
                @change.stop="changeStatus(task, $event.target.value)"
              >
                <option value="ToDo">К выполнению</option>
                <option value="InProgress">В работе</option>
                <option value="Done">Готово</option>
              </select>
            </article>
          </section>
        </div>
      </template>
    </section>
  </div>

  <div v-if="showWizard" class="modal-backdrop" @click.self="showWizard = false">
    <section class="modal">
      <div class="wizard-head">
        <div><p class="eyebrow">НОВЫЙ ПРОЕКТ</p><h2>Шаг {{ wizardStep }} из 5</h2></div>
        <button class="close" @click="showWizard = false">×</button>
      </div>
      <div class="progress"><i :style="{ width: `${wizardStep * 20}%` }"></i></div>

      <div v-if="wizardStep === 1" class="stack">
        <label>Название<input v-model="projectForm.name" required /></label>
        <div class="two">
          <label>Дата начала<input v-model="projectForm.startDate" type="date" /></label>
          <label>Дата окончания<input v-model="projectForm.endDate" type="date" /></label>
        </div>
        <label>Приоритет<input v-model.number="projectForm.priority" type="number" /></label>
      </div>
      <div v-if="wizardStep === 2" class="stack">
        <label>Компания-заказчик<input v-model="projectForm.customerName" /></label>
        <label>Компания-исполнитель<input v-model="projectForm.performerName" /></label>
      </div>
      <div v-if="wizardStep === 3" class="stack">
        <label>Руководитель проекта
          <input
            v-model="wizardEmployeeQuery"
            autocomplete="off"
            placeholder="Начните вводить имя, фамилию или email"
            @input="searchWizardEmployees"
          />
        </label>
        <div class="search-results">
          <button
            v-for="employee in wizardEmployeeResults"
            :key="employee.id"
            type="button"
            @click="selectManager(employee)"
          >
            <strong>{{ fullName(employee) }}</strong>
            <small>{{ employee.email }}</small>
          </button>
          <p v-if="wizardEmployeeLoading" class="muted">Поиск…</p>
          <p
            v-else-if="wizardEmployeeQuery && !wizardEmployeeResults.length && !projectForm.managerId"
            class="muted"
          >
            Ничего не найдено
          </p>
        </div>
        <p v-if="projectForm.managerId" class="selected-hint">
          Руководитель выбран
        </p>
      </div>
      <div v-if="wizardStep === 4" class="stack">
        <label>Поиск исполнителей
          <input
            v-model="wizardEmployeeQuery"
            autocomplete="off"
            placeholder="Введите часть имени, фамилии или email"
            @input="searchWizardEmployees"
          />
        </label>
        <div class="search-results">
          <button
            v-for="employee in wizardEmployeeResults"
            :key="employee.id"
            type="button"
            @click="togglePerformer(employee)"
          >
            <span
              class="selection-box"
              :class="{ selected: selectedPerformers.includes(employee.id) }"
            >
              {{ selectedPerformers.includes(employee.id) ? "✓" : "+" }}
            </span>
            <span>
              <strong>{{ fullName(employee) }}</strong>
              <small>{{ employee.email }}</small>
            </span>
          </button>
          <p v-if="wizardEmployeeLoading" class="muted">Поиск…</p>
        </div>
        <div v-if="selectedPerformers.length" class="selected-people">
          <span
            v-for="employeeId in selectedPerformers"
            :key="employeeId"
            class="badge"
          >
            {{ employeeName(employeeId) }}
            <button type="button" @click="selectedPerformers = selectedPerformers.filter(id => id !== employeeId)">×</button>
          </span>
        </div>
      </div>
      <div v-if="wizardStep === 5">
        <label class="dropzone" @dragover.prevent @drop.prevent="files = [...$event.dataTransfer.files]">
          <strong>Перетащите документы сюда</strong>
          <span>или нажмите, чтобы выбрать файлы до 10 МБ</span>
          <input type="file" multiple @change="files = [...$event.target.files]" />
        </label>
        <ul class="file-list"><li v-for="file in files" :key="file.name">{{ file.name }}</li></ul>
      </div>

      <footer>
        <button class="secondary" :disabled="wizardStep === 1" @click="wizardStep--">Назад</button>
        <button v-if="wizardStep < 5" class="primary" @click="advanceWizard">Продолжить</button>
        <button v-else class="primary" :disabled="busy" @click="createProject">Создать проект</button>
      </footer>
    </section>
  </div>

  <div
    v-if="showProject && selectedProject"
    class="modal-backdrop"
    @click.self="showProject = false"
  >
    <section class="modal project-modal">
      <div class="wizard-head">
        <div>
          <p class="eyebrow">ПРОЕКТ #{{ selectedProject.id }}</p>
          <h2>{{ selectedProject.name }}</h2>
        </div>
        <button class="close" @click="showProject = false">×</button>
      </div>

      <form class="stack project-edit" @submit.prevent="saveProject">
        <label>
          Название
          <input
            v-model="editProjectForm.name"
            :disabled="!isDirector"
            required
          />
        </label>
        <div class="two">
          <label>
            Заказчик
            <input
              v-model="editProjectForm.customerName"
              :disabled="!isDirector"
              required
            />
          </label>
          <label>
            Исполнитель
            <input
              v-model="editProjectForm.performerName"
              :disabled="!isDirector"
              required
            />
          </label>
        </div>
        <div class="three">
          <label>
            Начало
            <input
              v-model="editProjectForm.startDate"
              :disabled="!isDirector"
              type="date"
            />
          </label>
          <label>
            Окончание
            <input
              v-model="editProjectForm.endDate"
              :disabled="!isDirector"
              type="date"
            />
          </label>
          <label>
            Приоритет
            <input
              v-model.number="editProjectForm.priority"
              :disabled="!isDirector"
              type="number"
            />
          </label>
        </div>
        <label>
          Руководитель
          <select
            v-model="editProjectForm.managerId"
            :disabled="!isDirector"
          >
            <option
              v-for="employee in employees"
              :key="employee.id"
              :value="employee.id"
            >
              {{ fullName(employee) }}
            </option>
          </select>
        </label>
        <div v-if="isDirector" class="form-actions">
          <button class="primary">Сохранить изменения</button>
          <button class="danger-button" type="button" @click="deleteProject">
            Удалить проект
          </button>
        </div>
      </form>

      <section class="members-section">
        <div class="section-title">
          <div>
            <p class="eyebrow">КОМАНДА</p>
            <h3>Участники проекта</h3>
          </div>
          <span class="badge">{{ projectEmployees.length }}</span>
        </div>

        <form
          v-if="canManageSelectedProject"
          class="member-add"
          @submit.prevent="addProjectEmployee"
        >
          <select v-model="employeeToAdd" required>
            <option value="" disabled>Выберите сотрудника</option>
            <option
              v-for="employee in employees.filter(item =>
                !projectEmployees.some(member => member.id === item.id)
              )"
              :key="employee.id"
              :value="employee.id"
            >
              {{ fullName(employee) }}
            </option>
          </select>
          <button class="primary">Добавить</button>
        </form>

        <div class="member-list">
          <div
            v-for="employee in projectEmployees"
            :key="employee.id"
            class="member-row"
          >
            <div>
              <strong>{{ fullName(employee) }}</strong>
              <small>{{ employee.email }}</small>
            </div>
            <button
              v-if="canManageSelectedProject"
              class="danger-link"
              @click="removeProjectEmployee(employee.id)"
            >
              Убрать
            </button>
          </div>
          <p v-if="!projectEmployees.length" class="empty">
            В проект пока никто не добавлен.
          </p>
        </div>
      </section>
    </section>
  </div>

  <div
    v-if="showEmployee && selectedEmployee"
    class="modal-backdrop"
    @click.self="showEmployee = false"
  >
    <section class="modal">
      <div class="wizard-head">
        <div>
          <p class="eyebrow">СОТРУДНИК #{{ selectedEmployee.id }}</p>
          <h2>{{ fullName(selectedEmployee) }}</h2>
        </div>
        <button class="close" @click="showEmployee = false">×</button>
      </div>

      <form class="stack project-edit" @submit.prevent="saveEmployee">
        <div class="two">
          <label>Фамилия
            <input v-model="editEmployeeForm.surname" :disabled="!isDirector" required />
          </label>
          <label>Имя
            <input v-model="editEmployeeForm.name" :disabled="!isDirector" required />
          </label>
        </div>
        <label>Отчество
          <input v-model="editEmployeeForm.middleName" :disabled="!isDirector" />
        </label>
        <label>Email
          <input v-model="editEmployeeForm.email" :disabled="!isDirector" type="email" required />
        </label>
        <div v-if="isDirector" class="form-actions">
          <button class="primary">Сохранить</button>
          <button class="danger-button" type="button" @click="deleteSelectedEmployee">
            Удалить сотрудника
          </button>
        </div>
      </form>

      <form v-if="isDirector" class="stack account-form" @submit.prevent="createAccount">
        <div>
          <p class="eyebrow">ДОСТУП В СИСТЕМУ</p>
          <h3>Создать учётную запись</h3>
        </div>
        <div class="two">
          <label>Email для входа
            <input v-model="accountForm.email" type="email" required />
          </label>
          <label>Роль
            <select v-model="accountForm.role">
              <option value="Employee">Сотрудник</option>
              <option value="ProjectManager">Руководитель проекта</option>
              <option value="Director">Директор</option>
            </select>
          </label>
        </div>
        <label>Временный пароль
          <input
            v-model="accountForm.password"
            type="password"
            minlength="8"
            placeholder="Минимум 8 символов, A-z, цифра и знак"
            required
          />
        </label>
        <div class="form-actions">
          <button class="primary">Создать аккаунт</button>
          <button
            class="secondary"
            type="button"
            @click="resetAccountPassword"
          >
            Сменить временный пароль
          </button>
        </div>
      </form>
    </section>
  </div>

  <div
    v-if="showTask && selectedTask"
    class="modal-backdrop"
    @click.self="showTask = false"
  >
    <section class="modal">
      <div class="wizard-head">
        <div>
          <p class="eyebrow">
            ЗАДАЧА #{{ selectedTask.id }} · {{ projectName(selectedTask.projectId) }}
          </p>
          <h2>{{ selectedTask.name }}</h2>
        </div>
        <button class="close" @click="showTask = false">×</button>
      </div>

      <form class="stack" @submit.prevent="saveTask">
        <label>Название
          <input v-model="editTaskForm.name" :disabled="!canManageTasks" required />
        </label>
        <div class="two">
          <label>Исполнитель
            <select v-model="editTaskForm.assigneeId" :disabled="!canManageTasks">
              <option :value="null">Не назначен</option>
              <option
                v-for="employee in taskEmployees"
                :key="employee.id"
                :value="employee.id"
              >
                {{ fullName(employee) }}
              </option>
            </select>
          </label>
          <label>Приоритет
            <input
              v-model.number="editTaskForm.priority"
              :disabled="!canManageTasks"
              type="number"
            />
          </label>
        </div>
        <label>Комментарий
          <textarea
            v-model="editTaskForm.comment"
            :disabled="!canManageTasks"
            rows="5"
          ></textarea>
        </label>
        <label>Статус
          <select v-model="editTaskForm.status">
            <option value="ToDo">К выполнению</option>
            <option value="InProgress">В работе</option>
            <option value="Done">Готово</option>
          </select>
        </label>
        <div class="form-actions">
          <button class="primary">Сохранить</button>
          <button
            v-if="canManageTasks"
            class="danger-button"
            type="button"
            @click="deleteTask"
          >
            Удалить задачу
          </button>
        </div>
      </form>
    </section>
  </div>
</template>
