export async function api(path, options = {}) {
  const response = await fetch(`/api${path}`, {
    credentials: "include",
    headers: options.body instanceof FormData
      ? options.headers
      : { "Content-Type": "application/json", ...options.headers },
    ...options
  });

  if (response.status === 401) {
    window.dispatchEvent(new CustomEvent("auth-expired"));
  }

  if (!response.ok) {
    const error = await response.json().catch(() => ({}));
    const validationErrors = error.errors && !Array.isArray(error.errors)
      ? Object.values(error.errors).flat()
      : error.errors;
    const details = Array.isArray(validationErrors)
      ? validationErrors.join(" ")
      : "";
    throw new Error(
      error.message ||
      details ||
      error.title ||
      `Ошибка ${response.status}`
    );
  }

  if (response.status === 204) return null;
  return response.json();
}

export const fullName = employee =>
  [employee.surname, employee.name, employee.middleName]
    .filter(Boolean)
    .join(" ");
