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

## یادآوری معماری визуализация

برای دیاگرام‌های استاندارد: `mermaid` (همانند بالا استفاده شده).
برای نمایش تعاملی سلول‌ها / خواندن سطری در برابر ستونی: از کامپوننت `InteractiveTableVisualization` در پروژه استفاده کن (فایل‌های `Components/Visualizations/`).

> این فایل در ریشه پروژه (`src/PersonalSite/`) ذخیره شده تا هم محتوا حفظ شود و هم دیاگرام‌های `mermaid` در `BlogDetail` رندر شوند.
