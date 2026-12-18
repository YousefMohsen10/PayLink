# PayLink Deployment Options

For the concrete local deployment, health-check, and rollback commands, see [Local deployment and rollback](local-deployment.md).

## Executive comparison

| Criterion | Local Docker Compose | Cloud VM | Managed containers |
|---|---|---|---|
| Cost profile | Lowest incremental cost when run on an existing developer machine; no hosted runtime bill. | Low-to-medium fixed monthly cost for a small VM, plus storage, backups, bandwidth, and monitoring. | Usually medium-to-high for a small always-on environment; usage-based pricing can rise with replicas, CPU, memory, and managed dependencies. |
| Scaling | Single-machine scaling only; suitable for development and demonstrations. | Manual vertical scaling and configured horizontal scaling; the team owns load balancing and orchestration. | Simplest horizontal scaling through platform replicas/autoscaling, subject to platform and database limits. |
| Operational effort | Low setup effort, but depends on the developer machine and local Docker state. | Highest responsibility: OS patching, firewall, Docker runtime, backups, monitoring, and recovery. | Lower infrastructure maintenance; platform manages scheduling and much of the runtime health lifecycle. |
| Availability | Not intended for production availability. | Can be reliable with backups, monitoring, and redundancy, but these must be designed and operated. | Better built-in health and restart primitives; high availability still requires multiple instances and resilient data services. |
| Control | Full local control and easy debugging. | High control over networking, runtime, and host configuration. | Less host-level control; platform constraints and vendor-specific configuration apply. |
| Main risks | Laptop shutdown, local data loss, port conflicts, and configuration drift. | Single point of failure, security misconfiguration, patching gaps, and operational burden. | Vendor lock-in, service-specific limits, unexpected usage costs, and more complex local parity. |

## Recommendation by project stage

- **Development and coursework demo:** Use Docker Compose. It gives the team a reproducible stack with SQL Server, RabbitMQ, API, frontend, and mock providers without creating a cloud bill.
- **Small controlled pilot:** A cloud VM is a reasonable transitional option when the team needs host control and can own patching, backups, monitoring, and recovery. Avoid relying on one VM for critical payment availability.
- **Production growth:** Prefer managed containers when the team needs repeatable deployments, health-based restarts, and horizontal scaling. Pair them with managed or properly operated database and message-broker services, secret management, backups, and monitoring.

## Cost and risk guardrails

Exact prices depend on region, instance size, uptime, storage, network egress, and managed database/broker choices; compare current provider calculators before committing. Do not compare only compute prices: include SQL Server licensing/hosting, persistent storage, backups, outbound traffic, monitoring, and broker operations. Keep secrets in the target platform's secret store, use least-privilege identities, and test restore/rollback procedures before production use.
