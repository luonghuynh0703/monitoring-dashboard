const apiListEl = document.getElementById("apiList");
const logBodyEl = document.getElementById("logBody");
const logMetaEl = document.getElementById("logMeta");
const statusEl = document.getElementById("status");
const statusIndicatorEl = document.getElementById("statusIndicator");
const statusTextEl = document.getElementById("statusText");
const lastUpdatedEl = document.getElementById("lastUpdated");
const uptimeValueEl = document.getElementById("uptimeValue");
const errorRateValueEl = document.getElementById("errorRateValue");
const themeToggleEl = document.getElementById("themeToggle");
const userMenuEl = document.getElementById("userMenu");
const userMenuBtn = document.getElementById("userMenuBtn");
const userMenuMeta = document.getElementById("userMenuMeta");
const userLogoutBtn = document.getElementById("userLogoutBtn");
const loginPanelEl = document.getElementById("loginPanel");
const usernameEl = document.getElementById("username");
const passwordEl = document.getElementById("password");
const loginBtn = document.getElementById("loginBtn");
const chartCanvas = document.getElementById("latencyChart");
const errorChartCanvas = document.getElementById("errorChart");
const statsContentEl = document.getElementById("statsContent");
const endpointStatsEl = document.getElementById("endpointStats");
const alertsListEl = document.getElementById("alertsList");
const exportBtn = document.getElementById("exportBtn");
const sourceFormEl = document.getElementById("sourceForm");
const alertFormEl = document.getElementById("alertForm");
const alertRulesListEl = document.getElementById("alertRulesList");
const alertNameEl = document.getElementById("alertName");
const alertFailureRateEl = document.getElementById("alertFailureRate");
const alertLatencyEl = document.getElementById("alertLatency");
const alertWindowEl = document.getElementById("alertWindow");
const alertWebhookEl = document.getElementById("alertWebhook");
const createAlertBtn = document.getElementById("createAlertBtn");
const sourceNameEl = document.getElementById("sourceName");
const sourceTypeEl = document.getElementById("sourceType");
const sourceIntervalEl = document.getElementById("sourceInterval");
const websiteConfigEl = document.getElementById("websiteConfig");
const databaseConfigEl = document.getElementById("databaseConfig");
const websiteUrlEl = document.getElementById("websiteUrl");
const websiteMethodEl = document.getElementById("websiteMethod");
const websiteMethodsEl = document.getElementById("websiteMethods");
const telemetryConfigEl = document.getElementById("telemetryConfig");
const telemetryEnvironmentEl = document.getElementById("telemetryEnvironment");
const telemetryApiKeyEl = document.getElementById("telemetryApiKey");
const rotateTelemetryKeyBtn = document.getElementById("rotateTelemetryKeyBtn");
const dbProviderEl = document.getElementById("dbProvider");
const dbConnectionEl = document.getElementById("dbConnection");
const dbQueryEl = document.getElementById("dbQuery");
const createSourceBtn = document.getElementById("createSourceBtn");
const sourceFormTitleEl = document.getElementById("sourceFormTitle");
const cancelSourceEditBtn = document.getElementById("cancelSourceEditBtn");
const alertFormTitleEl = document.getElementById("alertFormTitle");
const cancelAlertEditBtn = document.getElementById("cancelAlertEditBtn");

let selectedSourceId = null;
let authToken = localStorage.getItem("authToken");
let chart = null;
let errorChart = null;
let dataPoints = [];
let cachedSources = [];
let cachedRules = [];
let isAdmin = false;
let editingSourceId = null;
let editingRuleId = null;
let editingSourceIsActive = true;
const prefersDarkMedia = window.matchMedia ? window.matchMedia("(prefers-color-scheme: dark)") : null;
const storedTheme = localStorage.getItem("theme");
let currentTheme = storedTheme || (prefersDarkMedia && prefersDarkMedia.matches ? "dark" : "light");

function setStatus(text) {
  statusEl.textContent = text;
}

function setAuthToken(token) {
  authToken = token;
  if (token) {
    localStorage.setItem("authToken", token);
    loginPanelEl.style.display = "none";
    const role = getRoleFromToken(token);
    isAdmin = role === "Admin";
    sourceFormEl.style.display = isAdmin ? "block" : "none";
    alertFormEl.style.display = isAdmin ? "block" : "none";
    if (!isAdmin) {
      resetSourceForm();
      resetAlertForm();
    }
    updateUserMenu(token);
  } else {
    localStorage.removeItem("authToken");
    loginPanelEl.style.display = "block";
    sourceFormEl.style.display = "none";
    alertFormEl.style.display = "none";
    isAdmin = false;
    resetSourceForm();
    resetAlertForm();
    if (userMenuEl) {
      userMenuEl.style.display = "none";
      userMenuEl.classList.remove("open");
    }
  }
}

function applyTheme(theme, persist = true) {
  currentTheme = theme;
  document.body.setAttribute("data-theme", theme);
  if (persist) {
    localStorage.setItem("theme", theme);
  }
  updateThemeToggleLabel();
}

function toggleTheme() {
  applyTheme(currentTheme === "dark" ? "light" : "dark", true);
}

function updateThemeToggleLabel() {
  themeToggleEl.textContent = currentTheme === "dark" ? "Theme: Dark" : "Theme: Light";
}

function resetSourceForm() {
  editingSourceId = null;
  editingSourceIsActive = true;
  if (sourceFormTitleEl) sourceFormTitleEl.textContent = "Add source (Admin)";
  createSourceBtn.textContent = "Create Source";
  if (cancelSourceEditBtn) cancelSourceEditBtn.style.display = "none";
  sourceNameEl.value = "";
  sourceIntervalEl.value = "";
  websiteUrlEl.value = "";
  websiteMethodEl.value = "";
  websiteMethodsEl.value = "";
  telemetryEnvironmentEl.value = "";
  telemetryApiKeyEl.value = "";
  dbProviderEl.value = "";
  dbConnectionEl.value = "";
  dbQueryEl.value = "";
  sourceTypeEl.value = "Website";
  toggleSourceConfig();
}

function resetAlertForm() {
  editingRuleId = null;
  if (alertFormTitleEl) alertFormTitleEl.textContent = "Add rule (Admin)";
  createAlertBtn.textContent = "Create Alert Rule";
  if (cancelAlertEditBtn) cancelAlertEditBtn.style.display = "none";
  alertNameEl.value = "";
  alertFailureRateEl.value = "";
  alertLatencyEl.value = "";
  alertWindowEl.value = "";
  alertWebhookEl.value = "";
}

function parseJwtPayload(token) {
  try {
    const parts = token.split(".");
    if (parts.length !== 3) return null;
    return JSON.parse(atob(parts[1]));
  } catch {
    return null;
  }
}

function getNameFromToken(token) {
  const payload = parseJwtPayload(token);
  if (!payload) return null;
  return (
    payload.name ||
    payload.unique_name ||
    payload["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name"] ||
    payload["http://schemas.microsoft.com/ws/2008/06/identity/claims/name"] ||
    null
  );
}

function getRoleFromToken(token) {
  const payload = parseJwtPayload(token);
  if (!payload) return null;
  return payload.role || payload["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] || null;
}

function updateUserMenu(token) {
  if (!userMenuEl) return;
  const name = getNameFromToken(token) || usernameEl.value.trim() || "User";
  const role = getRoleFromToken(token) || "Viewer";
  userMenuBtn.textContent = `${name} (${role})`;
  userMenuMeta.textContent = `Signed in as ${name} • ${role}`;
  userMenuEl.style.display = "inline-block";
}

async function fetchWithAuth(url, options = {}) {
  const headers = options.headers ? { ...options.headers } : {};
  if (authToken) {
    headers.Authorization = `Bearer ${authToken}`;
  }

  const response = await fetch(url, { ...options, headers });
  if (response.status === 401) {
    setAuthToken(null);
    setStatus("Unauthorized");
  }
  return response;
}

function renderSources(sources) {
  apiListEl.innerHTML = "";
  if (!sources.length) {
    apiListEl.innerHTML = '<div class="muted">No data sources found</div>';
    return;
  }

  cachedSources = sources;
  sources.forEach(source => {
    const item = document.createElement("div");
    item.className = "api-item item-row" + (source.id === selectedSourceId ? " active" : "");
    item.dataset.sourceId = source.id;
    item.onclick = () => selectSource(source.id);

    const main = document.createElement("div");
    main.className = "item-main";
    main.innerHTML = `
      <div>${source.name} • ${source.type}</div>
      <div class="muted">Every ${source.intervalSeconds}s</div>
    `;
    item.appendChild(main);

    const actions = document.createElement("div");
    actions.className = "item-actions";

    const status = document.createElement("span");
    status.className = `pill ${source.isActive ? "ok" : "warn"}`;
    status.textContent = source.isActive ? "Active" : "Paused";
    actions.appendChild(status);

    if (isAdmin) {
      const toggleBtn = document.createElement("button");
      toggleBtn.className = "btn small";
      toggleBtn.textContent = source.isActive ? "Pause" : "Activate";
      toggleBtn.onclick = (event) => {
        event.stopPropagation();
        toggleSourceActive(source.id, !source.isActive);
      };

      const editBtn = document.createElement("button");
      editBtn.className = "btn small";
      editBtn.textContent = "Edit";
      editBtn.onclick = (event) => {
        event.stopPropagation();
        startEditSource(source.id);
      };

      const deleteBtn = document.createElement("button");
      deleteBtn.className = "btn small";
      deleteBtn.textContent = "Delete";
      deleteBtn.onclick = (event) => {
        event.stopPropagation();
        deleteSource(source.id, source.name);
      };

      actions.appendChild(toggleBtn);
      actions.appendChild(editBtn);
      actions.appendChild(deleteBtn);
    }

    item.appendChild(actions);
    apiListEl.appendChild(item);
  });
}

function renderDataPoints(points) {
  dataPoints = points;
  updateStatusFromPoints(points);
  renderTable(points);
  updateChart(points);
  updateErrorChart(points);
}

function renderTable(points) {
  logBodyEl.innerHTML = "";
  logMetaEl.textContent = `Showing ${points.length} recent points`;

  points.forEach(point => {
    const row = document.createElement("tr");
    const status = point.isSuccess ? "OK" : "FAIL";
    const badgeClass = point.isSuccess ? "ok" : "fail";
    row.innerHTML = `
      <td>${new Date(point.collectedAtUtc).toISOString()}</td>
      <td><span class="badge ${badgeClass}">${status}</span></td>
      <td>${point.method || "-"}</td>
      <td title="${point.endpoint || ""}">${point.endpoint || "-"}</td>
      <td>${point.responseTimeMs}</td>
      <td>${point.errorMessage ?? ""}</td>
    `;
    logBodyEl.appendChild(row);
  });
}

function updateStatusFromPoints(points) {
  if (!points.length) {
    statusIndicatorEl.classList.remove("status-ok", "status-bad");
    statusIndicatorEl.classList.add("status-bad");
    statusTextEl.textContent = "No data";
    lastUpdatedEl.textContent = "--";
    return;
  }

  const latest = points[0];
  const isOk = latest.isSuccess;
  statusIndicatorEl.classList.toggle("status-ok", isOk);
  statusIndicatorEl.classList.toggle("status-bad", !isOk);
  statusTextEl.textContent = isOk ? "Running" : "Issues";
  lastUpdatedEl.textContent = new Date(latest.collectedAtUtc).toLocaleTimeString();
}

const chartPalette = [
  "#38bdf8",
  "#f87171",
  "#34d399",
  "#facc15",
  "#a78bfa",
  "#fb7185"
];

function hexToRgba(hex, alpha) {
  const sanitized = hex.replace("#", "");
  const bigint = parseInt(sanitized, 16);
  const r = (bigint >> 16) & 255;
  const g = (bigint >> 8) & 255;
  const b = bigint & 255;
  return `rgba(${r}, ${g}, ${b}, ${alpha})`;
}

function buildMethodDatasets(points, valueSelector, labelBuilder) {
  if (!points.length) {
    return { labels: [], datasets: [] };
  }

  const sorted = points
    .slice()
    .sort((a, b) => new Date(a.collectedAtUtc) - new Date(b.collectedAtUtc));

  const labels = [];
  const rows = new Map();
  const methods = Array.from(new Set(sorted.map(point => (point.method || "N/A").toUpperCase())));

  sorted.forEach(point => {
    const label = new Date(point.collectedAtUtc).toLocaleTimeString();
    if (!rows.has(label)) {
      rows.set(label, {});
      labels.push(label);
    }

    const methodKey = (point.method || "N/A").toUpperCase();
    rows.get(label)[methodKey] = valueSelector(point);
  });

  const datasets = methods.map((method, index) => {
    const color = chartPalette[index % chartPalette.length];
    return {
      label: labelBuilder(method),
      data: labels.map(label => {
        const row = rows.get(label);
        return row && Object.prototype.hasOwnProperty.call(row, method) ? row[method] : null;
      }),
      borderColor: color,
      backgroundColor: hexToRgba(color, 0.2),
      spanGaps: true,
      tension: 0.2
    };
  });

  return { labels, datasets };
}

function updateChart(points) {
  const { labels, datasets } = buildMethodDatasets(
    points,
    point => point.responseTimeMs,
    (method) => `Response Time (${method})`
  );

  if (!chart) {
    chart = new Chart(chartCanvas, {
      type: "line",
      data: {
        labels,
        datasets
      },
      options: {
        responsive: true,
        scales: {
          x: { ticks: { color: "#94a3b8" } },
          y: { ticks: { color: "#94a3b8" } }
        },
        plugins: { legend: { labels: { color: "#e2e8f0" } } }
      }
    });
    return;
  }

  chart.data.labels = labels;
  chart.data.datasets = datasets;
  chart.update();
}

function updateErrorChart(points) {
  const { labels, datasets } = buildMethodDatasets(
    points,
    point => (point.isSuccess ? 0 : 1),
    (method) => `Failures (${method})`
  );

  if (!errorChart) {
    errorChart = new Chart(errorChartCanvas, {
      type: "line",
      data: {
        labels,
        datasets
      },
      options: {
        responsive: true,
        scales: {
          x: { ticks: { color: "#94a3b8" } },
          y: { ticks: { color: "#94a3b8", stepSize: 1, max: 1 } }
        },
        plugins: { legend: { labels: { color: "#e2e8f0" } } }
      }
    });
    return;
  }

  errorChart.data.labels = labels;
  errorChart.data.datasets = datasets;
  errorChart.update();
}

async function loadSources() {
  const response = await fetchWithAuth("/api/data-sources");
  if (!response.ok) {
    apiListEl.innerHTML = '<div class="muted">Unable to load data sources</div>';
    return;
  }

  const sources = await response.json();
  renderSources(sources);
}

async function loadDataPoints() {
  if (!selectedSourceId) return;

  logMetaEl.textContent = "Loading metrics...";
  const response = await fetchWithAuth(`/api/data-sources/${selectedSourceId}/datapoints?limit=50`);
  if (!response.ok) {
    logBodyEl.innerHTML = "";
    logMetaEl.textContent = "Unable to load metrics";
    return;
  }

  const points = await response.json();
  renderDataPoints(points);
  await loadStats();
}

async function loadStats() {
  if (!selectedSourceId) return;
  const response = await fetchWithAuth(`/api/data-sources/${selectedSourceId}/stats?minutes=60&compareMinutes=60`);
  if (!response.ok) {
    statsContentEl.textContent = "Unable to load stats";
    endpointStatsEl.innerHTML = "";
    return;
  }

  const data = await response.json();
  const current = data.current;
  const previous = data.previous;
  const previousText = previous
    ? `Prev Err ${previous.errorRatePercent}% | Prev P95 ${previous.p95LatencyMs}ms`
    : "Prev: N/A";
  const uptime = (100 - current.errorRatePercent).toFixed(2);

  statsContentEl.textContent =
    `Err ${current.errorRatePercent}% | Uptime ${uptime}% | Avg ${current.averageLatencyMs}ms | ` +
    `P95 ${current.p95LatencyMs}ms | P99 ${current.p99LatencyMs}ms | ${previousText}`;

  uptimeValueEl.textContent = `${uptime}%`;
  errorRateValueEl.textContent = `${current.errorRatePercent}%`;

  await loadEndpointStats();
}

async function loadEndpointStats() {
  if (!selectedSourceId) return;
  const response = await fetchWithAuth(`/api/data-sources/${selectedSourceId}/stats/endpoints?minutes=60&limit=5`);
  if (!response.ok) {
    endpointStatsEl.innerHTML = "";
    return;
  }

  const stats = await response.json();
  renderEndpointStats(stats);
}

function renderEndpointStats(stats) {
  endpointStatsEl.innerHTML = "";
  if (!stats || !stats.length) {
    endpointStatsEl.innerHTML = '<div class="muted">No endpoint stats</div>';
    return;
  }

  stats.forEach(item => {
    const row = document.createElement("div");
    row.className = "api-item item-row";
    row.innerHTML = `
      <div class="item-main">
        <div>${item.endpoint}</div>
        <div class="muted">Err ${item.errorRatePercent}% | P95 ${item.p95LatencyMs}ms</div>
      </div>
      <div class="pill">${item.totalCount}</div>
    `;
    endpointStatsEl.appendChild(row);
  });
}

async function loadAlerts() {
  const response = await fetchWithAuth("/api/alert-events?limit=10");
  if (!response.ok) {
    alertsListEl.innerHTML = '<div class="muted">Unable to load alerts</div>';
    return;
  }

  const alerts = await response.json();
  renderAlerts(alerts);
}

async function loadAlertRules() {
  const response = await fetchWithAuth("/api/alert-rules");
  if (!response.ok) {
    alertRulesListEl.innerHTML = '<div class="muted">Unable to load alert rules</div>';
    return;
  }

  const rules = await response.json();
  renderAlertRules(rules);
}

function renderAlerts(alerts) {
  alertsListEl.innerHTML = "";
  if (!alerts.length) {
    alertsListEl.innerHTML = '<div class="muted">No alerts</div>';
    return;
  }

  alerts.forEach(alert => {
    const item = document.createElement("div");
    item.className = "api-item item-row";

    const main = document.createElement("div");
    main.className = "item-main";
    main.innerHTML = `
      <div>${new Date(alert.triggeredAtUtc).toLocaleTimeString()} - ${alert.message}</div>
      <div class="muted">${alert.isAcknowledged ? "Acknowledged" : "Needs review"}</div>
    `;
    item.appendChild(main);

    const actions = document.createElement("div");
    actions.className = "item-actions";

    const status = document.createElement("span");
    status.className = `pill ${alert.isAcknowledged ? "ok" : "warn"}`;
    status.textContent = alert.isAcknowledged ? "Acked" : "New";
    actions.appendChild(status);

    if (isAdmin && !alert.isAcknowledged) {
      const ackBtn = document.createElement("button");
      ackBtn.className = "btn small";
      ackBtn.textContent = "Ack";
      ackBtn.onclick = () => acknowledgeAlert(alert.id);
      actions.appendChild(ackBtn);
    }

    item.appendChild(actions);
    alertsListEl.appendChild(item);
  });
}

function renderAlertRules(rules) {
  alertRulesListEl.innerHTML = "";
  if (!rules.length) {
    alertRulesListEl.innerHTML = '<div class="muted">No alert rules</div>';
    return;
  }

  cachedRules = rules;
  rules.forEach(rule => {
    const item = document.createElement("div");
    item.className = "api-item item-row";

    const main = document.createElement("div");
    main.className = "item-main";
    main.innerHTML = `
      <div>${rule.name}</div>
      <div class="muted">Err ${rule.failureRateThresholdPercent}% | P95 ${rule.latencyThresholdMs}ms | ${rule.evaluationWindowMinutes}m</div>
    `;
    item.appendChild(main);

    const actions = document.createElement("div");
    actions.className = "item-actions";

    const status = document.createElement("span");
    status.className = `pill ${rule.isActive ? "ok" : "warn"}`;
    status.textContent = rule.isActive ? "Active" : "Paused";
    actions.appendChild(status);

    if (isAdmin) {
      const editBtn = document.createElement("button");
      editBtn.className = "btn small";
      editBtn.textContent = "Edit";
      editBtn.onclick = () => startEditRule(rule.id);

      const deleteBtn = document.createElement("button");
      deleteBtn.className = "btn small";
      deleteBtn.textContent = "Delete";
      deleteBtn.onclick = () => deleteAlertRule(rule.id, rule.name);

      actions.appendChild(editBtn);
      actions.appendChild(deleteBtn);
    }

    item.appendChild(actions);
    alertRulesListEl.appendChild(item);
  });
}

function selectSource(id) {
  selectedSourceId = id;
  Array.from(apiListEl.children).forEach(el => {
    if (el.dataset.sourceId === id) {
      el.classList.add("active");
    } else {
      el.classList.remove("active");
    }
  });
  loadDataPoints();
}

async function connectSignalR() {
  if (!window.signalR) {
    setStatus("SignalR unavailable (script not loaded)");
    console.warn("SignalR script was not loaded.");
    return;
  }

  const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/dashboard", {
      accessTokenFactory: () => authToken || ""
    })
    .withAutomaticReconnect()
    .build();

  connection.on("monitoring:datapoint-created", (payload) => {
    const sourceId = payload?.sourceId ?? payload?.SourceId;
    if (!sourceId || sourceId !== selectedSourceId) {
      return;
    }

    const point = payload?.dataPoint ?? payload?.DataPoint;
    if (!point) {
      loadDataPoints();
      return;
    }

    if (dataPoints.some(existing => existing.id === point.id)) {
      return;
    }

    dataPoints.unshift(point);
    if (dataPoints.length > 50) {
      dataPoints = dataPoints.slice(0, 50);
    }

    renderTable(dataPoints);
    updateChart(dataPoints);
    updateErrorChart(dataPoints);
  });

  connection.on("monitoring:alert-triggered", () => {
    loadAlerts();
    loadAlertRules();
  });

  connection.onreconnecting(() => setStatus("Reconnecting..."));
  connection.onreconnected(() => {
    setStatus("Connected");
    loadDataPoints();
    loadAlerts();
  });
  connection.onclose(() => setStatus("Disconnected"));

  await connection.start();
  setStatus("Connected");
}

function toggleSourceConfig() {
  const type = sourceTypeEl.value;
  if (type === "Database") {
    websiteConfigEl.style.display = "none";
    databaseConfigEl.style.display = "block";
    telemetryConfigEl.style.display = "none";
    rotateTelemetryKeyBtn.style.display = "none";
  } else if (type === "Telemetry") {
    websiteConfigEl.style.display = "none";
    databaseConfigEl.style.display = "none";
    telemetryConfigEl.style.display = "block";
    rotateTelemetryKeyBtn.style.display = "inline-block";
    rotateTelemetryKeyBtn.disabled = !editingSourceId;
  } else {
    websiteConfigEl.style.display = "block";
    databaseConfigEl.style.display = "none";
    telemetryConfigEl.style.display = "none";
    rotateTelemetryKeyBtn.style.display = "none";
  }
}

function buildSourcePayload() {
  const name = sourceNameEl.value.trim();
  const type = sourceTypeEl.value;
  const intervalSeconds = parseInt(sourceIntervalEl.value, 10) || 60;
  const payload = {
    name,
    type,
    intervalSeconds,
    isActive: editingSourceId ? editingSourceIsActive : true
  };

  if (type === "Website") {
    const methodsText = websiteMethodsEl.value.trim();
    const methods = methodsText
      ? methodsText.split(",").map(entry => entry.trim()).filter(Boolean)
      : [];

    payload.websiteConfig = {
      url: websiteUrlEl.value.trim(),
      method: websiteMethodEl.value.trim() || "GET",
      methods: methods.length ? methods : undefined
    };
  } else if (type === "Telemetry") {
    const environment = telemetryEnvironmentEl.value.trim();
    const apiKey = telemetryApiKeyEl.value.trim();
    payload.telemetryConfig = {
      environment: environment || null,
      apiKey: apiKey || null
    };
  } else {
    payload.databaseConfig = {
      provider: dbProviderEl.value.trim() || "SqlServer",
      connectionString: dbConnectionEl.value.trim(),
      query: dbQueryEl.value.trim() || "SELECT 1"
    };
  }

  return payload;
}

async function startEditSource(sourceId) {
  const source = cachedSources.find(item => item.id === sourceId);
  if (!source) return;

  editingSourceId = sourceId;
  editingSourceIsActive = source.isActive;
  if (sourceFormTitleEl) sourceFormTitleEl.textContent = "Edit source (Admin)";
  createSourceBtn.textContent = "Save Changes";
  if (cancelSourceEditBtn) cancelSourceEditBtn.style.display = "inline-block";
  rotateTelemetryKeyBtn.disabled = false;

  sourceNameEl.value = source.name;
  sourceTypeEl.value = source.type;
  sourceIntervalEl.value = source.intervalSeconds;
  toggleSourceConfig();

  const response = await fetchWithAuth(`/api/data-sources/${sourceId}/config`);
  if (!response.ok) {
    setStatus("Unable to load source config");
    return;
  }

  const config = await response.json();
  if (config.type === "Website" && config.websiteConfig) {
    websiteUrlEl.value = config.websiteConfig.url || "";
    websiteMethodEl.value = config.websiteConfig.method || "GET";
    websiteMethodsEl.value = Array.isArray(config.websiteConfig.methods)
      ? config.websiteConfig.methods.join(", ")
      : "";
  }
  if (config.type === "Telemetry" && config.telemetryConfig) {
    telemetryEnvironmentEl.value = config.telemetryConfig.environment || "";
    telemetryApiKeyEl.value = config.telemetryConfig.apiKey || "";
  }
  if (config.type === "Database" && config.databaseConfig) {
    dbProviderEl.value = config.databaseConfig.provider || "SqlServer";
    dbConnectionEl.value = config.databaseConfig.connectionString || "";
    dbQueryEl.value = config.databaseConfig.query || "SELECT 1";
  }
}

async function rotateTelemetryKey() {
  if (!editingSourceId) {
    setStatus("Select a telemetry source to rotate key");
    return;
  }

  const response = await fetchWithAuth(`/api/data-sources/${editingSourceId}/telemetry/rotate-key`, {
    method: "POST"
  });

  if (!response.ok) {
    setStatus("Rotate key failed");
    return;
  }

  const data = await response.json();
  telemetryApiKeyEl.value = data.apiKey || "";
  setStatus("API key rotated");
}

async function deleteSource(sourceId, name) {
  if (!confirm(`Delete data source "${name}"?`)) {
    return;
  }

  const response = await fetchWithAuth(`/api/data-sources/${sourceId}`, {
    method: "DELETE"
  });

  if (!response.ok) {
    setStatus("Delete failed");
    return;
  }

  if (selectedSourceId === sourceId) {
    selectedSourceId = null;
    logBodyEl.innerHTML = "";
    logMetaEl.textContent = "Select a source";
    statsContentEl.textContent = "Select a source";
  }

  resetSourceForm();
  await loadSources();
  setStatus("Source deleted");
}

async function toggleSourceActive(sourceId, isActive) {
  const response = await fetchWithAuth(`/api/data-sources/${sourceId}/toggle`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ isActive })
  });

  if (!response.ok) {
    setStatus("Toggle failed");
    return;
  }

  await loadSources();
  if (selectedSourceId === sourceId) {
    await loadDataPoints();
  }
  setStatus(isActive ? "Source activated" : "Source paused");
}

async function acknowledgeAlert(alertId) {
  const response = await fetchWithAuth(`/api/alert-events/${alertId}/ack`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ isAcknowledged: true })
  });

  if (!response.ok) {
    setStatus("Ack failed");
    return;
  }

  await loadAlerts();
}

function startEditRule(ruleId) {
  const rule = cachedRules.find(item => item.id === ruleId);
  if (!rule) return;

  editingRuleId = ruleId;
  if (alertFormTitleEl) alertFormTitleEl.textContent = "Edit rule (Admin)";
  createAlertBtn.textContent = "Save Changes";
  if (cancelAlertEditBtn) cancelAlertEditBtn.style.display = "inline-block";

  alertNameEl.value = rule.name;
  alertFailureRateEl.value = rule.failureRateThresholdPercent;
  alertLatencyEl.value = rule.latencyThresholdMs;
  alertWindowEl.value = rule.evaluationWindowMinutes;
  alertWebhookEl.value = rule.webhookUrl || "";
}

async function deleteAlertRule(ruleId, name) {
  if (!confirm(`Delete alert rule "${name}"?`)) {
    return;
  }

  const response = await fetchWithAuth(`/api/alert-rules/${ruleId}`, {
    method: "DELETE"
  });

  if (!response.ok) {
    setStatus("Delete rule failed");
    return;
  }

  resetAlertForm();
  await loadAlertRules();
  setStatus("Alert rule deleted");
}

async function createSource() {
  const body = buildSourcePayload();
  const isUpdate = Boolean(editingSourceId);
  const url = isUpdate ? `/api/data-sources/${editingSourceId}` : "/api/data-sources";
  const method = isUpdate ? "PUT" : "POST";

  const response = await fetchWithAuth(url, {
    method,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });

  if (!response.ok) {
    setStatus(isUpdate ? "Update failed" : "Create failed");
    return;
  }

  const data = await response.json();
  await loadSources();
  if (selectedSourceId === editingSourceId) {
    await loadDataPoints();
  }
  if (!isUpdate && body.type === "Telemetry" && data?.id) {
    await startEditSource(data.id);
  } else {
    resetSourceForm();
  }
  setStatus(isUpdate ? "Source updated" : "Source created");
}

async function createAlertRule() {
  if (!selectedSourceId && !editingRuleId) {
    setStatus("Select a source first");
    return;
  }

  const isUpdate = Boolean(editingRuleId);
  const existingRule = isUpdate ? cachedRules.find(rule => rule.id === editingRuleId) : null;
  const isActiveValue = isUpdate ? (existingRule?.isActive ?? true) : true;
  const body = {
    name: alertNameEl.value.trim(),
    failureRateThresholdPercent: parseInt(alertFailureRateEl.value, 10) || 20,
    latencyThresholdMs: parseInt(alertLatencyEl.value, 10) || 500,
    evaluationWindowMinutes: parseInt(alertWindowEl.value, 10) || 10,
    webhookUrl: alertWebhookEl.value.trim() || null,
    isActive: isActiveValue
  };

  if (!isUpdate) {
    body.dataSourceId = selectedSourceId;
  }

  const url = isUpdate ? `/api/alert-rules/${editingRuleId}` : "/api/alert-rules";
  const method = isUpdate ? "PUT" : "POST";

  const response = await fetchWithAuth(url, {
    method,
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });

  if (!response.ok) {
    setStatus(isUpdate ? "Update alert failed" : "Create alert failed");
    return;
  }

  await loadAlertRules();
  resetAlertForm();
  setStatus(isUpdate ? "Alert rule updated" : "Alert rule created");
}

async function exportCsv() {
  if (!selectedSourceId) return;
  const response = await fetchWithAuth(`/api/data-sources/${selectedSourceId}/export?minutes=60`);
  if (!response.ok) {
    setStatus("Export failed");
    return;
  }

  const blob = await response.blob();
  const url = window.URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = `datapoints-${selectedSourceId}.csv`;
  link.click();
  window.URL.revokeObjectURL(url);
}

async function login() {
  const username = usernameEl.value.trim();
  const password = passwordEl.value.trim();
  if (!username || !password) {
    setStatus("Enter credentials");
    return;
  }

  const response = await fetch("/api/auth/login", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ username, password })
  });

  if (!response.ok) {
    setStatus("Login failed");
    return;
  }

  const data = await response.json();
  setAuthToken(data.accessToken);
  await loadSources();
  await loadAlerts();
  await connectSignalR();
}

function logout() {
  setAuthToken(null);
  if (userMenuEl) {
    userMenuEl.classList.remove("open");
  }
  selectedSourceId = null;
  apiListEl.innerHTML = "";
  logBodyEl.innerHTML = "";
  alertsListEl.innerHTML = "";
  alertRulesListEl.innerHTML = "";
  statsContentEl.textContent = "Select a source";
  endpointStatsEl.innerHTML = "";
  uptimeValueEl.textContent = "--";
  errorRateValueEl.textContent = "--";
  statusTextEl.textContent = "Logged out";
  lastUpdatedEl.textContent = "--";
}

loginBtn.addEventListener("click", login);
createSourceBtn.addEventListener("click", createSource);
cancelSourceEditBtn.addEventListener("click", resetSourceForm);
sourceTypeEl.addEventListener("change", toggleSourceConfig);
exportBtn.addEventListener("click", exportCsv);
createAlertBtn.addEventListener("click", createAlertRule);
cancelAlertEditBtn.addEventListener("click", resetAlertForm);
themeToggleEl.addEventListener("click", toggleTheme);
userLogoutBtn.addEventListener("click", logout);
rotateTelemetryKeyBtn.addEventListener("click", rotateTelemetryKey);
userMenuBtn.addEventListener("click", (event) => {
  event.stopPropagation();
  userMenuEl.classList.toggle("open");
});
document.addEventListener("click", () => {
  if (userMenuEl) {
    userMenuEl.classList.remove("open");
  }
});

(async () => {
  applyTheme(currentTheme, Boolean(storedTheme));
  if (authToken) {
    setAuthToken(authToken);
    await loadSources();
    await loadAlerts();
    await loadAlertRules();
    await connectSignalR();
  } else {
    setStatus("Login required");
  }
})();

toggleSourceConfig();
