# Telemetry Ingestion SDK (Minimal)

Use this when you want to push **real client request metrics** into the dashboard.

## API Endpoint
```
POST /api/telemetry/requests
Header: X-Api-Key: <your-telemetry-api-key>
```

### Payload
```json
{
  "endpoint": "/api/orders",
  "method": "GET",
  "statusCode": 200,
  "durationMs": 123,
  "errorMessage": null,
  "timestampUtc": "2026-04-07T10:15:00Z"
}
```

## JavaScript (browser)
```javascript
async function sendTelemetry(baseUrl, apiKey, payload) {
  const response = await fetch(`${baseUrl}/api/telemetry/requests`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      "X-Api-Key": apiKey
    },
    body: JSON.stringify(payload)
  });

  if (!response.ok) {
    throw new Error(`Telemetry failed: ${response.status}`);
  }
}

// Example usage
sendTelemetry("https://your-dashboard-host", "YOUR_API_KEY", {
  endpoint: "/api/orders",
  method: "GET",
  statusCode: 200,
  durationMs: 120,
  errorMessage: null,
  timestampUtc: new Date().toISOString()
});
```

## C# (server-side)
```csharp
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

var http = new HttpClient();
http.DefaultRequestHeaders.Add("X-Api-Key", "<YOUR_API_KEY>");

var payload = new
{
    endpoint = "/api/orders",
    method = "GET",
    statusCode = 200,
    durationMs = 120,
    errorMessage = (string?)null,
    timestampUtc = DateTime.UtcNow
};

var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
var response = await http.PostAsync("https://your-dashboard-host/api/telemetry/requests", content);
response.EnsureSuccessStatusCode();
```

## Notes
- Use one **Telemetry data source** per application or environment.
- Rotate the API key in the dashboard UI if it is leaked.
- Default rate limit: **300 requests/minute per API key**.
