#!/usr/bin/env bash
set -euo pipefail

project_dir="$(cd "$(dirname "$0")/.." && pwd)"
test_dir="$(mktemp -d /tmp/cibers-role-test.XXXXXX)"
test_db="$test_dir/roles.db"
test_log="$test_dir/server.log"
base_url="http://127.0.0.1:5297"

director_cookie="$test_dir/director.cookie"
manager_cookie="$test_dir/manager.cookie"
employee_cookie="$test_dir/employee.cookie"

server_pid=""
cleanup() {
  if [[ -n "$server_pid" ]]; then
    kill "$server_pid" 2>/dev/null || true
    wait "$server_pid" 2>/dev/null || true
  fi
  rm -rf "$test_dir"
}
trap cleanup EXIT

fail() {
  echo "FAIL: $1"
  echo "Server log: $test_log"
  exit 1
}

expect_status() {
  local expected="$1"
  local actual="$2"
  local label="$3"
  [[ "$actual" == "$expected" ]] ||
    fail "$label: expected $expected, received $actual"
  echo "PASS: $label ($actual)"
}

cd "$project_dir"
ASPNETCORE_ENVIRONMENT=Development \
SeedDemoData=false \
ConnectionStrings__DefaultConnection="Data Source=$test_db" \
dotnet run --no-build --no-launch-profile --urls "$base_url" \
  >"$test_log" 2>&1 &
server_pid="$!"

for _ in {1..40}; do
  if curl -fsS "$base_url/" >/dev/null 2>&1; then
    break
  fi
  sleep 0.25
done

unauthorized_status="$(
  curl -sS -o /dev/null -w '%{http_code}' "$base_url/api/projects"
)"
expect_status 401 "$unauthorized_status" "anonymous access is denied"

director_login="$(
  curl -fsS -c "$director_cookie" \
    -H 'Content-Type: application/json' \
    -d '{"email":"director@cibers.local","password":"ChangeMe123!"}' \
    "$base_url/api/auth/login"
)"
director_employee_id="$(printf '%s' "$director_login" | jq -r '.employeeId')"

manager_employee="$(
  curl -fsS -b "$director_cookie" \
    -H 'Content-Type: application/json' \
    -d '{"name":"Mila","surname":"Manager","middleName":null,"email":"manager@role.test"}' \
    "$base_url/api/employees"
)"
manager_id="$(printf '%s' "$manager_employee" | jq -r '.id')"

worker_employee="$(
  curl -fsS -b "$director_cookie" \
    -H 'Content-Type: application/json' \
    -d '{"name":"Evan","surname":"Employee","middleName":null,"email":"employee@role.test"}' \
    "$base_url/api/employees"
)"
worker_id="$(printf '%s' "$worker_employee" | jq -r '.id')"

outsider_employee="$(
  curl -fsS -b "$director_cookie" \
    -H 'Content-Type: application/json' \
    -d '{"name":"Otto","surname":"Outsider","middleName":null,"email":"outsider@role.test"}' \
    "$base_url/api/employees"
)"
outsider_id="$(printf '%s' "$outsider_employee" | jq -r '.id')"

search_results="$(
  curl -fsS -b "$director_cookie" \
    "$base_url/api/employees/search?query=Mana&limit=20"
)"
[[ "$(printf '%s' "$search_results" | jq 'length')" == "1" ]] ||
  fail "partial employee search must return the matching employee"
echo "PASS: partial employee search works through AJAX endpoint"

curl -fsS -b "$director_cookie" \
  -H 'Content-Type: application/json' \
  -d "{\"email\":\"manager@role.test\",\"password\":\"Manager123!\",\"employeeId\":$manager_id,\"role\":\"ProjectManager\"}" \
  "$base_url/api/users" >/dev/null
curl -fsS -b "$director_cookie" \
  -H 'Content-Type: application/json' \
  -d "{\"email\":\"employee@role.test\",\"password\":\"Employee123!\",\"employeeId\":$worker_id,\"role\":\"Employee\"}" \
  "$base_url/api/users" >/dev/null

project="$(
  curl -fsS -b "$director_cookie" \
    -H 'Content-Type: application/json' \
    -d "{\"name\":\"Role test\",\"customerName\":\"Customer\",\"performerName\":\"CIBERS\",\"priority\":2,\"startDate\":\"2026-07-25\",\"endDate\":\"2026-08-25\",\"managerId\":$manager_id}" \
    "$base_url/api/projects"
)"
project_id="$(printf '%s' "$project" | jq -r '.id')"

curl -fsS -b "$director_cookie" -X POST \
  "$base_url/api/projects/$project_id/employees/$worker_id" >/dev/null

curl -fsS -c "$manager_cookie" \
  -H 'Content-Type: application/json' \
  -d '{"email":"manager@role.test","password":"Manager123!"}' \
  "$base_url/api/auth/login" >/dev/null

manager_projects="$(
  curl -fsS -b "$manager_cookie" "$base_url/api/projects"
)"
[[ "$(printf '%s' "$manager_projects" | jq 'length')" == "1" ]] ||
  fail "manager must see exactly their project"
echo "PASS: manager sees their project"

manager_create_employee_status="$(
  curl -sS -o /dev/null -w '%{http_code}' -b "$manager_cookie" \
    -H 'Content-Type: application/json' \
    -d '{"name":"No","surname":"Access","middleName":null,"email":"no-access@role.test"}' \
    "$base_url/api/employees"
)"
expect_status 403 "$manager_create_employee_status" \
  "manager cannot create employees"

manager_add_status="$(
  curl -sS -o /dev/null -w '%{http_code}' -b "$manager_cookie" \
    -X POST "$base_url/api/projects/$project_id/employees/$outsider_id"
)"
expect_status 204 "$manager_add_status" \
  "manager can assign employees to their project"

task="$(
  curl -fsS -b "$manager_cookie" \
    -H 'Content-Type: application/json' \
    -d "{\"name\":\"Role task\",\"projectId\":$project_id,\"assigneeId\":$worker_id,\"comment\":\"Access check\",\"priority\":1}" \
    "$base_url/api/tasks"
)"
task_id="$(printf '%s' "$task" | jq -r '.id')"
echo "PASS: manager can create and assign a task"

curl -fsS -c "$employee_cookie" \
  -H 'Content-Type: application/json' \
  -d '{"email":"employee@role.test","password":"Employee123!"}' \
  "$base_url/api/auth/login" >/dev/null

employee_projects="$(
  curl -fsS -b "$employee_cookie" "$base_url/api/projects"
)"
[[ "$(printf '%s' "$employee_projects" | jq 'length')" == "1" ]] ||
  fail "employee must see projects they participate in"
echo "PASS: employee sees their project"

employee_tasks="$(
  curl -fsS -b "$employee_cookie" "$base_url/api/tasks"
)"
[[ "$(printf '%s' "$employee_tasks" | jq 'length')" == "1" ]] ||
  fail "employee must see assigned tasks"
echo "PASS: employee sees assigned tasks"

employee_patch_status="$(
  curl -sS -o /dev/null -w '%{http_code}' -b "$employee_cookie" \
    -X PATCH -H 'Content-Type: application/json' \
    -d '{"status":"Done"}' "$base_url/api/tasks/$task_id/status"
)"
expect_status 200 "$employee_patch_status" \
  "employee can change their task status"

employee_put_status="$(
  curl -sS -o /dev/null -w '%{http_code}' -b "$employee_cookie" \
    -X PUT -H 'Content-Type: application/json' \
    -d "{\"name\":\"Forbidden edit\",\"assigneeId\":$worker_id,\"comment\":null,\"priority\":5,\"status\":\"Done\"}" \
    "$base_url/api/tasks/$task_id"
)"
expect_status 403 "$employee_put_status" \
  "employee cannot fully edit a task"

director_projects="$(
  curl -fsS -b "$director_cookie" "$base_url/api/projects"
)"
[[ "$(printf '%s' "$director_projects" | jq 'length')" == "1" ]] ||
  fail "director must see every project"
echo "PASS: director sees and manages all entities"

echo "All role smoke tests passed."
