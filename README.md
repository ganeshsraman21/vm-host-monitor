# VM Host Monitor

![CI](https://github.com/ganeshsraman21/vm-host-monitor/actions/workflows/ci.yml/badge.svg?branch=dev)

A .NET 10 backend service that manages the **lifecycle of virtual machines** through a hypervisor abstraction and monitors **live host resources from the Linux kernel**.

It models the kind of management layer that sits on top of hypervisors such as KVM (via libvirt), VMware ESXi or Hyper-V: creating, starting, stopping, snapshotting and deleting VMs safely under concurrent requests.

> **Note:** the hypervisor is currently **simulated** behind the `IHypervisorClient` interface, so the project runs anywhere at zero cost. The design allows a real libvirt/KVM implementation to be plugged in without changing the API or business rules.

---

## Features

- **VM lifecycle API**: create, list, get, start, stop, force-stop, snapshot, delete
- **VM state machine**: `Stopped → Starting → Running → Stopping → Stopped`, with invalid transitions rejected (e.g. you can't delete a running VM)
- **Concurrency-safe operations**: only one lifecycle operation per VM at a time; competing requests fail fast with `409 Conflict`
- **Safe cancellation**: if an operation is cancelled mid-way (e.g. SIGTERM during boot), the VM is rolled back to a consistent state
- **Live host metrics** read directly from Linux `/proc` (memory, CPU load averages)
- **Standard error responses** using RFC 9457 ProblemDetails (`400`, `404`, `409`, `503`)
- **Containerised**: multi-stage Docker build running as a non-root user
- **CI on every PR**: build, tests and Docker image build via GitHub Actions

## Architecture

Clean Architecture with dependencies pointing inwards:

```
VmHostMonitor.Api             → HTTP endpoints, error handling, startup
        │
        ▼
VmHostMonitor.Infrastructure  → Simulated hypervisor, /proc metrics reader
        │
        ▼
VmHostMonitor.Core            → Domain rules: VM state machine, contracts (no dependencies)
```

| Project            | Responsibility                                                                                            |
| ------------------ | --------------------------------------------------------------------------------------------------------- |
| `Core`             | `VirtualMachine` state machine, domain exceptions, `IHypervisorClient` and `IHostMetricsReader` contracts |
| `Infrastructure`   | `SimulatedHypervisorClient` (thread-safe), `ProcHostMetricsReader`, dependency registration               |
| `Api`              | Minimal API endpoints, exception → ProblemDetails mapping, OpenAPI document                               |
| `UnitTests`        | State machine rules and `/proc` parsing                                                                   |
| `IntegrationTests` | End-to-end HTTP tests (in progress)                                                                       |

## Key design decisions

| Decision                                            | Why                                                                                                               |
| --------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------- |
| `ConcurrentDictionary` for VM storage               | Safe concurrent reads and writes across HTTP requests                                                             |
| Per-VM `SemaphoreSlim` for lifecycle operations     | Serialises operations on the same VM without blocking other VMs                                                   |
| Separate lightweight `Lock` for state reads         | Reads never wait for a slow boot, so callers can observe `Starting`                                               |
| Fail fast (`409`) instead of queuing                | Avoids request pile-up under load                                                                                 |
| Force-stop bypasses the operation lock              | Must work even if a start or stop hangs, like `virsh destroy`                                                     |
| Immutable `VmInfo` snapshots returned to callers    | Callers never see half-updated state                                                                              |
| `TimeProvider` abstraction                          | Time-dependent logic is testable without real delays                                                              |
| `CultureInfo.InvariantCulture` when parsing `/proc` | Prevents locale-specific parsing bugs (e.g. `,` vs `.` decimals)                                                  |
| `TreatWarningsAsErrors`                             | Caught a high-severity CVE in a transitive dependency (`Microsoft.OpenApi`), fixed by pinning the patched version |

## Running it

**With Docker** (recommended; host metrics need Linux):

```bash
docker build -t vm-host-monitor .
docker run --rm -p 8080:8080 vm-host-monitor
```

**Try it:**

```bash
# Create a VM
curl -X POST http://localhost:8080/vms -H "Content-Type: application/json" \
  -d '{"name":"web-01","cpuCores":2,"memoryMb":2048}'

# Start it (replace <id> with the id returned above)
curl -X POST http://localhost:8080/vms/<id>/start

# Live host metrics from /proc
curl http://localhost:8080/host/metrics
```

**Run the tests:**

```bash
dotnet test
```

## API

| Method   | Route                  | Description                                |
| -------- | ---------------------- | ------------------------------------------ |
| `GET`    | `/vms`                 | List all VMs                               |
| `GET`    | `/vms/{id}`            | Get one VM                                 |
| `POST`   | `/vms`                 | Create a VM                                |
| `POST`   | `/vms/{id}/start`      | Start a VM                                 |
| `POST`   | `/vms/{id}/stop`       | Gracefully stop a VM                       |
| `POST`   | `/vms/{id}/force-stop` | Force a VM off immediately                 |
| `POST`   | `/vms/{id}/snapshots`  | Take a snapshot                            |
| `DELETE` | `/vms/{id}`            | Delete a stopped VM                        |
| `GET`    | `/host/metrics`        | Live host memory and CPU load (Linux only) |
| `GET`    | `/openapi/v1.json`     | OpenAPI document                           |

## Engineering workflow

- **Branching:** `feature/*` → PR → `dev` → PR → `main`
- **Branch protection:** no direct pushes; PRs require green CI
- **Commits:** [Conventional Commits](https://www.conventionalcommits.org/)
- **CI:** GitHub Actions builds, tests and builds the Docker image on every PR

## Roadmap

- [ ] Background metrics collector using `Channel<T>` (producer–consumer)
- [ ] Integration tests with `WebApplicationFactory`
- [ ] Health check endpoints for Kubernetes / OpenShift probes
- [ ] Allocation-free `/proc` parsing with `Span<T>` and `ArrayPool<T>`, measured with BenchmarkDotNet
- [ ] Real `LibvirtHypervisorClient` against KVM on a Linux host with nested virtualisation

## Tech stack

.NET 10 · ASP.NET Core Minimal APIs · xUnit · Docker · GitHub Actions · Linux `/proc`
