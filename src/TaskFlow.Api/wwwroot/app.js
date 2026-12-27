"use strict";
(() => {
  const $ = (id) => document.getElementById(id);
  const state = { token: sessionStorage.getItem("tf.token"), user: JSON.parse(sessionStorage.getItem("tf.user") || "null"),
    mode: "login", projects: [], current: null, page: 1, totalPages: 1 };

  function show(el, visible) { el.classList.toggle("hidden", !visible); }
  function showError(el, err) { el.textContent = err; show(el, !!err); }
  function text(value) { const s = document.createElement("span"); s.textContent = value ?? ""; return s.innerHTML; }

  async function api(path, options = {}) {
    const headers = { "Content-Type": "application/json" };
    if (state.token) headers.Authorization = `Bearer ${state.token}`;
    const res = await fetch(path, { ...options, headers });
    if (res.status === 401 && state.token) { logout(); throw new Error("Your session has ended. Please log in again."); }
    if (res.status === 204) return null;
    const body = await res.json().catch(() => null);
    if (!res.ok) {
      if (body?.errors) throw new Error(Object.values(body.errors).flat().join(" "));
      throw new Error(body?.detail || body?.title || `Request failed (${res.status}).`);
    }
    return body;
  }

  // ── Auth ──────────────────────────────────────────────────────────────
  function setMode(mode) {
    state.mode = mode;
    $("tab-login").classList.toggle("active", mode === "login");
    $("tab-register").classList.toggle("active", mode === "register");
    show($("name-field"), mode === "register");
    show($("pw-hint"), mode === "register");
    $("displayName").required = mode === "register";
    $("password").autocomplete = mode === "register" ? "new-password" : "current-password";
    $("auth-submit").textContent = mode === "register" ? "Create account" : "Log in";
    showError($("auth-error"), "");
  }
  $("tab-login").onclick = () => setMode("login");
  $("tab-register").onclick = () => setMode("register");

  $("auth-form").onsubmit = async (e) => {
    e.preventDefault();
    showError($("auth-error"), "");
    $("auth-submit").disabled = true;
    try {
      const payload = { email: $("email").value.trim(), password: $("password").value };
      if (state.mode === "register") payload.displayName = $("displayName").value.trim();
      const auth = await api(`/api/auth/${state.mode === "register" ? "register" : "login"}`,
        { method: "POST", body: JSON.stringify(payload) });
      state.token = auth.accessToken;
      state.user = { email: auth.email, displayName: auth.displayName };
      sessionStorage.setItem("tf.token", state.token);
      sessionStorage.setItem("tf.user", JSON.stringify(state.user));
      $("password").value = "";
      await enterApp();
    } catch (err) {
      showError($("auth-error"), err.message);
    } finally {
      $("auth-submit").disabled = false;
    }
  };

  function logout() {
    state.token = null; state.user = null; state.current = null;
    sessionStorage.removeItem("tf.token"); sessionStorage.removeItem("tf.user");
    show($("app"), false); show($("auth"), true); show($("who"), false); show($("logout"), false);
  }
  $("logout").onclick = logout;

  async function enterApp() {
    show($("auth"), false); show($("app"), true);
    $("who").textContent = state.user?.displayName || state.user?.email || "";
    show($("who"), true); show($("logout"), true);
    await loadProjects();
  }

  // ── Projects ──────────────────────────────────────────────────────────
  async function loadProjects(selectId) {
    const result = await api("/api/projects?pageSize=100");
    state.projects = result.items;
    const list = $("projects");
    list.innerHTML = state.projects.length ? "" : `<li class="empty" style="cursor: default;">No projects yet.</li>`;
    for (const p of state.projects) {
      const li = document.createElement("li");
      li.innerHTML = `<span>${text(p.name)}</span><span class="pill gray">${p.taskCount}</span>`;
      li.classList.toggle("active", p.id === (selectId ?? state.current?.id));
      li.onclick = () => selectProject(p.id);
      list.appendChild(li);
    }
    const target = selectId ?? state.current?.id;
    if (target && state.projects.some((p) => p.id === target)) await selectProject(target, false);
    else { state.current = null; show($("project-view"), false); show($("no-project"), true); }
  }

  async function selectProject(id, refreshList = true) {
    state.current = state.projects.find((p) => p.id === id);
    state.page = 1;
    if (refreshList) [...$("projects").children].forEach((li, i) => li.classList.toggle("active", state.projects[i]?.id === id));
    $("project-title").textContent = state.current.name;
    $("project-meta").textContent = `Created ${new Date(state.current.createdAtUtc).toLocaleDateString()}`;
    show($("no-project"), false); show($("project-view"), true);
    await loadTasks();
  }

  $("project-form").onsubmit = async (e) => {
    e.preventDefault();
    try {
      const p = await api("/api/projects", { method: "POST", body: JSON.stringify({ name: $("project-name").value.trim(), description: null }) });
      $("project-name").value = "";
      await loadProjects(p.id);
    } catch (err) { alert(err.message); }
  };

  $("delete-project").onclick = async () => {
    if (!state.current || !confirm(`Delete "${state.current.name}" and all its tasks?`)) return;
    await api(`/api/projects/${state.current.id}`, { method: "DELETE" });
    state.current = null;
    await loadProjects();
  };

  // ── Tasks ─────────────────────────────────────────────────────────────
  const statusLabel = { Todo: "To do", InProgress: "In progress", Done: "Done" };
  const priorityPill = { Low: "gray", Medium: "", High: "red" };

  async function loadTasks() {
    showError($("app-error"), "");
    const status = $("status-filter").value;
    const query = new URLSearchParams({ page: state.page, pageSize: 10 });
    if (status) query.set("status", status);
    const result = await api(`/api/projects/${state.current.id}/tasks?${query}`);
    state.totalPages = Math.max(1, Math.ceil(result.totalCount / result.pageSize));
    const body = $("tasks");
    body.innerHTML = result.items.length ? "" : `<tr><td colspan="5" class="empty">No tasks here yet.</td></tr>`;
    for (const t of result.items) {
      const tr = document.createElement("tr");
      tr.innerHTML = `
        <td style="${t.status === "Done" ? "text-decoration: line-through; color: var(--muted);" : ""}">${text(t.title)}</td>
        <td><span class="pill ${priorityPill[t.priority]}">${t.priority}</span></td>
        <td class="muted">${t.dueDate ?? ""}</td>
        <td><select aria-label="Status">${Object.entries(statusLabel).map(([v, l]) =>
          `<option value="${v}" ${v === t.status ? "selected" : ""}>${l}</option>`).join("")}</select></td>
        <td class="num"><button class="danger small" type="button">Delete</button></td>`;
      tr.querySelector("select").onchange = async (e) => {
        try {
          await api(`/api/projects/${state.current.id}/tasks/${t.id}`, { method: "PUT", body: JSON.stringify({
            title: t.title, description: t.description, status: e.target.value, priority: t.priority, dueDate: t.dueDate }) });
          await loadTasks();
        } catch (err) { showError($("app-error"), err.message); }
      };
      tr.querySelector("button").onclick = async () => {
        await api(`/api/projects/${state.current.id}/tasks/${t.id}`, { method: "DELETE" });
        await refreshAfterChange();
      };
      body.appendChild(tr);
    }
    $("page-info").textContent = `${result.totalCount} task${result.totalCount === 1 ? "" : "s"} · page ${result.page} of ${state.totalPages}`;
    $("prev").disabled = state.page <= 1;
    $("next").disabled = state.page >= state.totalPages;
  }

  async function refreshAfterChange() {
    await loadTasks();
    const result = await api("/api/projects?pageSize=100");
    state.projects = result.items;
    [...$("projects").children].forEach((li, i) => {
      const pill = li.querySelector(".pill");
      if (pill && state.projects[i]) pill.textContent = state.projects[i].taskCount;
    });
  }

  $("task-form").onsubmit = async (e) => {
    e.preventDefault();
    try {
      await api(`/api/projects/${state.current.id}/tasks`, { method: "POST", body: JSON.stringify({
        title: $("task-title").value.trim(), description: null, priority: $("task-priority").value,
        dueDate: $("task-due").value || null }) });
      $("task-title").value = ""; $("task-due").value = "";
      await refreshAfterChange();
    } catch (err) { showError($("app-error"), err.message); }
  };

  $("status-filter").onchange = () => { state.page = 1; loadTasks(); };
  $("prev").onclick = () => { state.page--; loadTasks(); };
  $("next").onclick = () => { state.page++; loadTasks(); };

  if (state.token) enterApp().catch(() => logout()); else setMode("login");
})();
