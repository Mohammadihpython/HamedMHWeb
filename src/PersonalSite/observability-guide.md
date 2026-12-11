# Observability — معماری و راه‌اندازی

## مقدمه و مفاهیم پایه

**Observability** = توانایی درک وضعیت داخلی یک سیستم از طریق خروجی‌های آن.

سه رکن اصلی:

### 1. Logs (لاگ‌ها)
رویدادهای متنی در زمان اجرا:

```csharp
[2026-05-18 10:23:45] INFO: User 12345 submitted form ABC
[2026-05-18 10:23:46] ERROR: Database connection failed
```

### 2. Traces (ردیابی‌ها)
مسیر کامل یک درخواست در سیستم توزیع‌شده:

```csharp
HTTP Request → Controller → Service → Database → RabbitMQ → Consumer
     100ms        10ms        50ms       30ms        5ms        200ms
```

### 3. Metrics (معیارها)
داده‌های عددی برای سنجش عملکرد:

```csharp
Request per second: 1250
Average response time: 85ms
Memory usage: 512MB
Error rate: 0.02%
```

---

## نمودارهای انیمیشنی معماری Observability

### جریان کامل Telemetry

<div dir="rtl" align="center">

<svg viewBox="0 0 1200 720" width="100%" role="img" aria-label="نحوه عبور Logs Traces Metrics از OpenTelemetry Collector به Loki Jaeger Prometheus و Grafana" xmlns="http://www.w3.org/2000/svg">
  <defs>
    <linearGradient id="appG" x1="0" x2="1">
      <stop offset="0%" stop-color="#111827"/><stop offset="100%" stop-color="#374151"/>
    </linearGradient>
    <linearGradient id="collG" x1="0" x2="1">
      <stop offset="0%" stop-color="#4f46e5"/><stop offset="100%" stop-color="#7c3aed"/>
    </linearGradient>
    <linearGradient id="sinkG" x1="0" x2="1">
      <stop offset="0%" stop-color="#0f172a"/><stop offset="100%" stop-color="#1e293b"/>
    </linearGradient>
    <filter id="sh"><feDropShadow dx="0" dy="4" stdDeviation="8" flood-opacity=".15"/></filter>
  </defs>

  <!-- Input pipes -->
  <path id="in1" d="M250 195 H430" fill="none" stroke="#94a3b8" stroke-width="3" stroke-linecap="round"/>
  <path id="in2" d="M250 315 H430" fill="none" stroke="#94a3b8" stroke-width="3" stroke-linecap="round"/>
  <path id="in3" d="M250 435 H430" fill="none" stroke="#94a3b8" stroke-width="3" stroke-linecap="round"/>

  <!-- Output pipes -->
  <path id="out1" d="M830 195 H960" fill="none" stroke="#94a3b8" stroke-width="3" stroke-linecap="round"/>
  <path id="out2" d="M830 315 H960" fill="none" stroke="#94a3b8" stroke-width="3" stroke-linecap="round"/>
  <path id="out3" d="M830 435 H960" fill="none" stroke="#94a3b8" stroke-width="3" stroke-linecap="round"/>

  <!-- Down pipe to Grafana -->
  <path id="down1" d="M1010 226 V500" fill="none" stroke="#475569" stroke-width="2" stroke-dasharray="6 4"/>
  <path id="down2" d="M1010 345 V500" fill="none" stroke="#475569" stroke-width="2" stroke-dasharray="6 4"/>
  <path id="down3" d="M1010 455 V500" fill="none" stroke="#475569" stroke-width="2" stroke-dasharray="6 4"/>

  <!-- ASP.NET Core -->
  <rect x="40" y="90" width="210" height="470" rx="16" fill="url(#appG)" filter="url(#sh)"/>
  <text x="145" y="135" text-anchor="middle" fill="#fff" font-size="20" font-weight="bold">ASP.NET Core</text>
  <text x="145" y="160" text-anchor="middle" fill="#9ca3af" font-size="14">Application</text>

  <rect x="75" y="190" width="140" height="50" rx="10" fill="#1f2937"/>
  <text x="145" y="220" text-anchor="middle" fill="#e2e8f0" font-size="15">Logs</text>

  <rect x="75" y="300" width="140" height="50" rx="10" fill="#1f2937"/>
  <text x="145" y="330" text-anchor="middle" fill="#e2e8f0" font-size="15">Traces</text>

  <rect x="75" y="410" width="140" height="50" rx="10" fill="#1f2937"/>
  <text x="145" y="440" text-anchor="middle" fill="#e2e8f0" font-size="15">Metrics</text>

  <text x="145" y="510" text-anchor="middle" fill="#6b7280" font-size="13">OTLP</text>

  <!-- Collector -->
  <rect x="430" y="70" width="400" height="560" rx="16" fill="url(#collG)" filter="url(#sh)"/>
  <text x="630" y="120" text-anchor="middle" fill="#fff" font-size="20" font-weight="bold">OpenTelemetry</text>
  <text x="630" y="148" text-anchor="middle" fill="#c4b5fd" font-size="14">Collector</text>

  <!-- Spinner -->
  <g transform="translate(575, 210)">
    <circle r="24" fill="none" stroke="rgba(255,255,255,.12)" stroke-width="4"/>
    <path d="M0 -20 A20 20 0 1 1 -17.3 10" fill="none" stroke="#fff" stroke-width="3" stroke-linecap="round">
      <animateTransform attributeName="transform" type="rotate" from="0" to="360" dur="4s" repeatCount="indefinite"/>
    </path>
  </g>

  <!-- Internal pipeline -->
  <rect x="470" y="230" width="320" height="44" rx="8" fill="rgba(255,255,255,.1)"/>
  <text x="630" y="258" text-anchor="middle" fill="#e2e8f0" font-size="14">Receiver — OTLP gRPC :4317 / HTTP :4318</text>

  <rect x="470" y="294" width="320" height="44" rx="8" fill="rgba(255,255,255,.1)"/>
  <text x="630" y="322" text-anchor="middle" fill="#e2e8f0" font-size="14">Processor — batch, memory_limiter</text>

  <rect x="470" y="358" width="320" height="44" rx="8" fill="rgba(255,255,255,.1)"/>
  <text x="630" y="386" text-anchor="middle" fill="#e2e8f0" font-size="14">Pipeline — traces / metrics / logs</text>

  <rect x="470" y="422" width="320" height="44" rx="8" fill="rgba(255,255,255,.1)"/>
  <text x="630" y="450" text-anchor="middle" fill="#e2e8f0" font-size="14">Exporter — OTLP / Prometheus / Loki</text>

  <!-- Input animated dots -->
  <circle r="5" fill="#38bdf8">
    <animateMotion dur="3s" repeatCount="indefinite"><mpath href="#in1"/></animateMotion>
  </circle>
  <circle r="5" fill="#a78bfa">
    <animateMotion dur="3s" repeatCount="indefinite" begin="-1s"><mpath href="#in2"/></animateMotion>
  </circle>
  <circle r="5" fill="#34d399">
    <animateMotion dur="3s" repeatCount="indefinite" begin="-2s"><mpath href="#in3"/></animateMotion>
  </circle>

  <!-- Output animated dots -->
  <circle r="4" fill="#38bdf8">
    <animateMotion dur="2.5s" repeatCount="indefinite"><mpath href="#out1"/></animateMotion>
  </circle>
  <circle r="4" fill="#a78bfa">
    <animateMotion dur="2.5s" repeatCount="indefinite" begin="-0.8s"><mpath href="#out2"/></animateMotion>
  </circle>
  <circle r="4" fill="#34d399">
    <animateMotion dur="2.5s" repeatCount="indefinite" begin="-1.6s"><mpath href="#out3"/></animateMotion>
  </circle>

  <!-- Loki -->
  <rect x="960" y="160" width="140" height="60" rx="10" fill="url(#sinkG)" filter="url(#sh)"/>
  <text x="1030" y="190" text-anchor="middle" fill="#e2e8f0" font-size="15">Loki</text>
  <text x="1030" y="208" text-anchor="middle" fill="#94a3b8" font-size="11">Logs</text>

  <!-- Jaeger -->
  <rect x="960" y="270" width="140" height="60" rx="10" fill="url(#sinkG)" filter="url(#sh)"/>
  <text x="1030" y="300" text-anchor="middle" fill="#e2e8f0" font-size="15">Jaeger</text>
  <text x="1030" y="318" text-anchor="middle" fill="#94a3b8" font-size="11">Traces</text>

  <!-- Prometheus -->
  <rect x="960" y="380" width="140" height="60" rx="10" fill="url(#sinkG)" filter="url(#sh)"/>
  <text x="1030" y="410" text-anchor="middle" fill="#e2e8f0" font-size="15">Prometheus</text>
  <text x="1030" y="428" text-anchor="middle" fill="#94a3b8" font-size="11">Metrics</text>

  <!-- Grafana -->
  <rect x="960" y="500" width="140" height="56" rx="10" fill="url(#sinkG)" filter="url(#sh)"/>
  <text x="1030" y="528" text-anchor="middle" fill="#e2e8f0" font-size="15">Grafana</text>
  <text x="1030" y="546" text-anchor="middle" fill="#94a3b8" font-size="11">Dashboard</text>

  <!-- Port labels -->
  <text x="630" y="650" text-anchor="middle" fill="#6b7280" font-size="12">gRPC :4317 &nbsp;|&nbsp; HTTP :4318 &nbsp;|&nbsp; Metrics :8889</text>

  <!-- Pulse on Collector -->
  <circle cx="630" cy="350" r="60" fill="none" stroke="rgba(255,255,255,.08)" stroke-width="2">
    <animate attributeName="r" values="60;90;60" dur="3s" repeatCount="indefinite"/>
    <animate attributeName="opacity" values="1;.4;1" dur="3s" repeatCount="indefinite"/>
  </circle>
</svg>

</div>

### معماری داخلی Collector

<div dir="rtl" align="center">

<svg viewBox="0 0 1200 400" width="100%" role="img" aria-label="ساختار داخلی OpenTelemetry Collector: Receiver Processor Pipeline Exporter" xmlns="http://www.w3.org/2000/svg">
  <defs>
    <linearGradient id="recG" x1="0" x2="1">
      <stop offset="0%" stop-color="#0ea5e9"/><stop offset="100%" stop-color="#0284c7"/>
    </linearGradient>
    <linearGradient id="procG" x1="0" x2="1">
      <stop offset="0%" stop-color="#f59e0b"/><stop offset="100%" stop-color="#d97706"/>
    </linearGradient>
    <linearGradient id="pipeG" x1="0" x2="1">
      <stop offset="0%" stop-color="#8b5cf6"/><stop offset="100%" stop-color="#7c3aed"/>
    </linearGradient>
    <linearGradient id="expG" x1="0" x2="1">
      <stop offset="0%" stop-color="#10b981"/><stop offset="100%" stop-color="#059669"/>
    </linearGradient>
    <filter id="sh2"><feDropShadow dx="0" dy="4" stdDeviation="6" flood-opacity=".15"/></filter>
  </defs>

  <!-- Flow path -->
  <path id="flow" d="M80 200 H380 L420 200 L460 120 L460 60 L560 60 L600 100 L600 160" fill="none"/>
  <path id="flow2" d="M600 240 H660 L700 240 L740 300 L740 360 L820 360" fill="none"/>

  <!-- Receiver -->
  <rect x="30" y="90" width="200" height="220" rx="16" fill="url(#recG)" filter="url(#sh2)"/>
  <text x="130" y="160" text-anchor="middle" fill="#fff" font-size="22" font-weight="bold">Receiver</text>
  <text x="130" y="195" text-anchor="middle" fill="#e0f2fe" font-size="14">OTLP gRPC</text>
  <text x="130" y="220" text-anchor="middle" fill="#e0f2fe" font-size="14">:4317</text>
  <text x="130" y="255" text-anchor="middle" fill="#e0f2fe" font-size="14">OTLP HTTP</text>
  <text x="130" y="280" text-anchor="middle" fill="#e0f2fe" font-size="14">:4318</text>
  <text x="130" y="315" text-anchor="middle" fill="#e0f2fe" font-size="14">Prometheus</text>
  <text x="130" y="340" text-anchor="middle" fill="#e0f2fe" font-size="14">:8889</text>

  <!-- Processor -->
  <rect x="420" y="90" width="200" height="220" rx="16" fill="url(#procG)" filter="url(#sh2)"/>
  <text x="520" y="160" text-anchor="middle" fill="#fff" font-size="22" font-weight="bold">Processor</text>
  <text x="520" y="195" text-anchor="middle" fill="#fef3c7" font-size="14">batch</text>
  <text x="520" y="220" text-anchor="middle" fill="#fef3c7" font-size="14">timeout: 10s</text>
  <text x="520" y="255" text-anchor="middle" fill="#fef3c7" font-size="14">memory_limiter</text>
  <text x="520" y="280" text-anchor="middle" fill="#fef3c7" font-size="14">limit: 512MiB</text>
  <text x="520" y="315" text-anchor="middle" fill="#fef3c7" font-size="14">check_interval: 1s</text>
  <text x="520" y="340" text-anchor="middle" fill="#fef3c7" font-size="14">send_batch_size: 1024</text>

  <!-- Pipeline -->
  <rect x="420" y="330" width="200" height="60" rx="10" fill="url(#pipeG)" filter="url(#sh2)"/>
  <text x="520" y="358" text-anchor="middle" fill="#fff" font-size="18" font-weight="bold">Pipeline</text>
  <text x="520" y="380" text-anchor="middle" fill="#e9d5ff" font-size="13">traces | metrics | logs</text>

  <!-- Exporter -->
  <rect x="820" y="90" width="200" height="220" rx="16" fill="url(#expG)" filter="url(#sh2)"/>
  <text x="920" y="160" text-anchor="middle" fill="#fff" font-size="22" font-weight="bold">Exporter</text>
  <text x="920" y="195" text-anchor="middle" fill="#d1fae5" font-size="14">OTLP → Jaeger</text>
  <text x="920" y="220" text-anchor="middle" fill="#d1fae5" font-size="14">:4317</text>
  <text x="920" y="255" text-anchor="middle" fill="#d1fae5" font-size="14">Prometheus</text>
  <text x="920" y="280" text-anchor="middle" fill="#d1fae5" font-size="14">:8889</text>
  <text x="920" y="315" text-anchor="middle" fill="#d1fae5" font-size="14">Loki</text>
  <text x="920" y="340" text-anchor="middle" fill="#d1fae5" font-size="14">:3100</text>

  <!-- Animated dots -->
  <circle r="6" fill="#fff" opacity=".9">
    <animateMotion dur="3s" repeatCount="indefinite"><mpath href="#flow"/></animateMotion>
  </circle>
  <circle r="5" fill="#fef3c7" opacity=".8">
    <animateMotion dur="3s" repeatCount="indefinite" begin="-1s"><mpath href="#flow"/></animateMotion>
  </circle>
  <circle r="6" fill="#fff" opacity=".9">
    <animateMotion dur="3s" repeatCount="indefinite" begin="-2s"><mpath href="#flow2"/></animateMotion>
  </circle>
  <circle r="5" fill="#d1fae5" opacity=".8">
    <animateMotion dur="3s" repeatCount="indefinite" begin="-0.5s"><mpath href="#flow2"/></animateMotion>
  </circle>

  <!-- Arrows between stages -->
  <text x="400" y="195" text-anchor="middle" fill="#94a3b8" font-size="28" font-weight="bold">→</text>
  <text x="400" y="365" text-anchor="middle" fill="#94a3b8" font-size="28" font-weight="bold">→</text>
  <text x="620" y="245" text-anchor="middle" fill="#94a3b8" font-size="28" font-weight="bold">→</text>
  <text x="780" y="245" text-anchor="middle" fill="#94a3b8" font-size="28" font-weight="bold">→</text>

  <!-- Labels -->
  <text x="130" y="40" text-anchor="middle" fill="#0ea5e9" font-size="16" font-weight="bold">📥</text>
  <text x="520" y="40" text-anchor="middle" fill="#f59e0b" font-size="16" font-weight="bold">⚙️</text>
  <text x="520" y="430" text-anchor="middle" fill="#8b5cf6" font-size="16" font-weight="bold">🔀</text>
  <text x="920" y="40" text-anchor="middle" fill="#10b981" font-size="16" font-weight="bold">📤</text>
</svg>

</div>

---

## معماری کلی سیستم

```mermaid
flowchart TD
    subgraph App[ASP.NET Core Application]
        A[Controllers]
        B[Services]
        C[Database / EF Core]
    end

    A -->|Logs| L[Serilog / OTLP]
    B -->|Traces| T[OpenTelemetry Tracing]
    C -->|Metrics| M[Prometheus / Metrics]

    L --> O[OTLP Collector]
    T --> O
    M --> O

    O -->|Traces| J[Jaeger]
    O -->|Metrics| P[Prometheus]
    O -->|Logs| LK[Loki]

    J --> G[Grafana Dashboard]
    P --> G
    LK --> G
```

---

## نصب و راه‌اندازی زیرساخت

### 1. پیکج‌های NuGet

```bash
dotnet add package OpenTelemetry.Extensions.Hosting
dotnet add package OpenTelemetry.Instrumentation.AspNetCore
dotnet add package OpenTelemetry.Instrumentation.Http
dotnet add package OpenTelemetry.Instrumentation.SqlClient
dotnet add package OpenTelemetry.Instrumentation.EntityFrameworkCore
dotnet add package OpenTelemetry.Exporter.OpenTelemetryProtocol
dotnet add package OpenTelemetry.Exporter.Prometheus.AspNetCore
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.OpenTelemetry
dotnet add package Serilog.Enrichers.Environment
dotnet add package Serilog.Enrichers.Thread
dotnet add package Serilog.Enrichers.Span
dotnet add package Serilog.Settings.Configuration
```

### 2. ساخت `docker-compose.yml`

```yaml
version: '3.8'
services:
  otel-collector:
    image: otel/opentelemetry-collector-contrib:latest
    ports:
      - "4317:4317"
      - "4318:4318"
      - "8888:8888"
      - "8889:8889"
  jaeger:
    image: jaegertracing/all-in-one:latest
    ports:
      - "16686:16686"
  prometheus:
    image: prom/prometheus:latest
    ports:
      - "9090:9090"
  loki:
    image: grafana/loki:latest
    ports:
      - "3100:3100"
  grafana:
    image: grafana/grafana:latest
    ports:
      - "3000:3000"
```

```mermaid
flowchart LR
    subgraph Docker[Docker Compose Network]
        OC[otel-collector]
        J[jaeger]
        P[prometheus]
        LK[loki]
        G[grafana]
    end
    OC -->|4317/4318| J
    OC -->|8889| P
    OC -->|3100| LK
    P --> G
    LK --> G
    J --> G
```

### 3. پیکربندی OpenTelemetry Collector

```yaml
receivers:
  otlp:
    protocols:
      grpc: { endpoint: 0.0.0.0:4317 }
      http: { endpoint: 0.0.0.0:4318 }
processors:
  batch: { timeout: 10s, send_batch_size: 1024 }
  memory_limiter: { check_interval: 1s, limit_mib: 512 }
exporters:
  otlp/jaeger:
    endpoint: jaeger:4317
    tls: { insecure: true }
  prometheus:
    endpoint: "0.0.0.0:8889"
    namespace: "bpms"
  loki:
    endpoint: http://loki:3100/loki/api/v1/push
service:
  pipelines:
    traces: { receivers: [otlp], processors: [memory_limiter,batch], exporters: [otlp/jaeger] }
    metrics: { receivers: [otlp], processors: [memory_limiter,batch], exporters: [prometheus] }
    logs: { receivers: [otlp], processors: [memory_limiter,batch], exporters: [loki] }
```

---

## پیکربندی OpenTelemetry در ASP.NET Core

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSqlClientInstrumentation()
        .AddEntityFrameworkCoreInstrumentation()
        .AddOtlpExporter())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddPrometheusExporter()
        .AddOtlpExporter());
```

---

## نتایج — داشبورد Grafana

```mermaid
graph LR
    Request --> Controller
    Controller --> Service --> DB
    DB --> Cache --> Response
    Response --> Metrics --> Prometheus
    Metrics --> Traces --> Jaeger
    Logs --> Loki
    Prometheus --> Grafana
    Jaeger --> Grafana
    Loki --> Grafana
```

---

## یادآوری معماری تصویری

برای دیاگرام‌های استاندارد: `mermaid` (همانند بالا استفاده شده).
برای نمایش تعاملی سلول‌ها / خواندن سطری در برابر ستونی: از کامپوننت `InteractiveTableVisualization` در پروژه استفاده کن (فایل‌های `Components/Visualizations/`).

> این فایل در ریشه پروژه (`src/PersonalSite/`) ذخیره شده تا هم محتوا حفظ شود و هم دیاگرام‌های `mermaid` در `BlogDetail` رندر شوند.
