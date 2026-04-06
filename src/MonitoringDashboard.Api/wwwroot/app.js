const apiListEl = document.getElementById("apiList");
const logBodyEl = document.getElementById("logBody");
const logMetaEl = document.getElementById("logMeta");
const statusEl = document.getElementById("status");
const loginPanelEl = document.getElementById("loginPanel");
const usernameEl = document.getElementById("username");
const passwordEl = document.getElementById("password");
const loginBtn = document.getElementById("loginBtn");
const chartCanvas = document.getElementById("latencyChart");
const errorChartCanvas = document.getElementById("errorChart");
const statsContentEl = document.getElementById("statsContent");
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
const dbProviderEl = document.getElementById("dbProvider");
const dbConnectionEl = document.getElementById("dbConnection");
const dbQueryEl = document.getElementById("dbQuery");
const createSourceBtn = document.getElementById("createSourceBtn");

let selectedSourceId = null;
let authToken = localStorage.getItem("authToken");
let chart = null;
let errorChart = null;
let dataPoints = [];

function setStatus(text) {
  statusEl.textContent = text;
}

function setAuthToken(token) {
  authToken = token;
  if (token) {
    localStorage.setItem("authToken", token);
    loginPanelEl.style.display = "none";
    const role = getRoleFromToken(token);
    const isAdmin = role === "Admin";
    sourceFormEl.style.display = isAdmin ? "block" : "none";
    alertFormEl.style.display = isAdmin ? "block" : "none";
  } else {
    localStorage.removeItem("authToken");
    loginPanelEl.style.display = "block";
    sourceFormEl.style.display = "none";
    alertFormEl.style.display = "none";
  }
}

function getRoleFromToken(token) {
  try {
    const parts = token.split(".");
    if (parts.length !== 3) return null;
    const payload = JSON.parse(atob(parts[1]));
    return payload.role || payload["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] || null;
  } catch {
    return null;
  }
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

  sources.forEach(source => {
    const item = document.createElement("div");
    item.className = "api-item" + (source.id === selectedSourceId ? " active" : "");
    item.textContent = `${source.name} (${source.type})`;
    item.onclick = () => selectSource(source.id, source.name);
    apiListEl.appendChild(item);
  });
}

function renderDataPoints(points) {
  dataPoints = points;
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
      <td>${point.responseTimeMs}</td>
      <td>${point.errorMessage ?? ""}</td>
    `;
    logBodyEl.appendChild(row);
  });
}

function updateChart(points) {
  const labels = points
    .slice()
    .reverse()
    .map(point => new Date(point.collectedAtUtc).toLocaleTimeString());
  const values = points
    .slice()
    .reverse()
    .map(point => point.responseTimeMs);

  if (!chart) {
    chart = new Chart(chartCanvas, {
      type: "line",
      data: {
        labels,
        datasets: [{
          label: "Response Time (ms)",
          data: values,
          borderColor: "#38bdf8",
          backgroundColor: "rgba(56, 189, 248, 0.2)",
          tension: 0.2
        }]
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
  chart.data.datasets[0].data = values;
  chart.update();
}

function updateErrorChart(points) {
  const labels = points
    .slice()
    .reverse()
    .map(point => new Date(point.collectedAtUtc).toLocaleTimeString());
  const values = points
    .slice()
    .reverse()
    .map(point => (point.isSuccess ? 0 : 1));

  if (!errorChart) {
    errorChart = new Chart(errorChartCanvas, {
      type: "line",
      data: {
        labels,
        datasets: [{
          label: "Failures (1=Fail)",
          data: values,
          borderColor: "#f87171",
          backgroundColor: "rgba(248, 113, 113, 0.2)",
          tension: 0.2
        }]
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
  errorChart.data.datasets[0].data = values;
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
}

async function loadAlerts() {
  const response = await fetchWithAuth("/api/alert-events?limit=10");
  if (!response.ok) {
    alertsListEl.innerHTML = '<div class="muted">Unable to load alerts</div>';
    return;
  }

  const alerts = await response.json();
  alertsListEl.innerHTML = "";
  if (!alerts.length) {
    alertsListEl.innerHTML = '<div class="muted">No alerts</div>';
    return;
  }

  alerts.forEach(alert => {
    const item = document.createElement("div");
    item.className = "api-item";
    item.textContent = `${new Date(alert.triggeredAtUtc).toLocaleTimeString()} - ${alert.message}`;
    alertsListEl.appendChild(item);
  });
}

async function loadAlertRules() {
  const response = await fetchWithAuth("/api/alert-rules");
  if (!response.ok) {
    alertRulesListEl.innerHTML = '<div class="muted">Unable to load alert rules</div>';
    return;
  }

  const rules = await response.json();
  alertRulesListEl.innerHTML = "";
  if (!rules.length) {
    alertRulesListEl.innerHTML = '<div class="muted">No alert rules</div>';
    return;
  }

  rules.forEach(rule => {
    const item = document.createElement("div");
    item.className = "api-item";
    item.textContent = `${rule.name} | Err ${rule.failureRateThresholdPercent}% | P95 ${rule.latencyThresholdMs}ms`;
    alertRulesListEl.appendChild(item);
  });
}

function selectSource(id, name) {
  selectedSourceId = id;
  Array.from(apiListEl.children).forEach(el => el.classList.remove("active"));
  const selected = Array.from(apiListEl.children).find(el => el.textContent.startsWith(name));
  if (selected) selected.classList.add("active");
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
  } else {
    websiteConfigEl.style.display = "block";
    databaseConfigEl.style.display = "none";
  }
}

async function createSource() {
  const name = sourceNameEl.value.trim();
  const type = sourceTypeEl.value;
  const intervalSeconds = parseInt(sourceIntervalEl.value, 10) || 60;

  const body = {
    name,
    type,
    intervalSeconds,
    isActive: true
  };

  if (type === "Website") {
    body.websiteConfig = {
      url: websiteUrlEl.value.trim(),
      method: websiteMethodEl.value.trim() || "GET"
    };
  } else {
    body.databaseConfig = {
      provider: dbProviderEl.value.trim() || "SqlServer",
      connectionString: dbConnectionEl.value.trim(),
      query: dbQueryEl.value.trim() || "SELECT 1"
    };
  }

  const response = await fetchWithAuth("/api/data-sources", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });

  if (!response.ok) {
    setStatus("Create failed");
    return;
  }

  await loadSources();
  setStatus("Source created");
}

async function createAlertRule() {
  if (!selectedSourceId) {
    setStatus("Select a source first");
    return;
  }

  const body = {
    dataSourceId: selectedSourceId,
    name: alertNameEl.value.trim(),
    failureRateThresholdPercent: parseInt(alertFailureRateEl.value, 10) || 20,
    latencyThresholdMs: parseInt(alertLatencyEl.value, 10) || 500,
    evaluationWindowMinutes: parseInt(alertWindowEl.value, 10) || 10,
    webhookUrl: alertWebhookEl.value.trim() || null,
    isActive: true
  };

  const response = await fetchWithAuth("/api/alert-rules", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });

  if (!response.ok) {
    setStatus("Create alert failed");
    return;
  }

  await loadAlertRules();
  setStatus("Alert rule created");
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

loginBtn.addEventListener("click", login);
createSourceBtn.addEventListener("click", createSource);
sourceTypeEl.addEventListener("change", toggleSourceConfig);
exportBtn.addEventListener("click", exportCsv);
createAlertBtn.addEventListener("click", createAlertRule);

(async () => {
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
