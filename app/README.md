# JtlDemo REST service

The .NET 8 service has two entry points. Both map the same health, configuration, items, customers, and stats endpoints. The Windows host also maps document previews and installed printers.

| Project | Target | Responsibility |
| --- | --- | --- |
| `JtlDemo.Abstractions` | `net8.0` | Defines the module contract, `IApiModule`. |
| `JtlDemo.Rest.Server` | `net8.0` | Supplies the shared endpoints and the Items, Customers, and Stats modules. |
| `JtlDemo.Rest.Host.Linux` | `net8.0` | Runs the portable API and is the Linux container entry point. |
| `JtlDemo.Modules.Windows` | `net8.0-windows` | Renders PNG previews with GDI+ and enumerates installed printers. |
| `JtlDemo.Rest.Host.Windows` | `net8.0-windows` | Adds the Windows modules to the shared catalog. |

Stats moved into the shared library because its implementation only returns a number. The portable host builds from the shared library and abstractions. The Dockerfile copies just these three projects into its build stage.

## Build and test

Run these commands from the repository root. The Linux host tests check its three shared modules and all five endpoints.

```sh
dotnet build app/src/JtlDemo.Linux/JtlDemo.Rest.Host.Linux
dotnet test app/tests/JtlDemo.Linux.Tests
```

On Windows, `dotnet test app/JtlDemo.sln` also checks that the Windows host registers all five modules. After configuring Wawi, run `dotnet run --project app/src/JtlDemo.Windows/JtlDemo.Rest.Host.Windows`. In Event Viewer, open **Windows Logs → Application** to find the Information event `JtlDemo REST host starting` from the `Application` source.

## Configure the Wawi connection string

Both hosts read `ConnectionStrings:Wawi`. For a local demo, set `Wawi` to `"local-demo"` under `ConnectionStrings` in the host project's `appsettings.json`. The environment variable `ConnectionStrings__Wawi` overrides the file. Existing Windows installations must supply the previous registry value through configuration before upgrading. Keep credentials out of source control.

For Azure Container Apps, store the connection string in Key Vault. Grant the app's managed identity the **Key Vault Secrets User** role on an RBAC-enabled vault, create a Container Apps secret named `wawi` referencing the vault secret URI with that identity, and bind `ConnectionStrings__Wawi` to `secretref:wawi`. [Azure Container Apps secret configuration](https://learn.microsoft.com/en-us/azure/container-apps/manage-secrets)

## Run the Linux container

From the repository root, use Docker in Linux-container mode. The build uses digest-pinned Alpine images matching the project's .NET 8 target. The final stage contains the ASP.NET Core runtime and the published Linux host. It runs as the base image's non-root user. Microsoft support for .NET 8 ended on November 10, 2026. [Microsoft support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)

The build excludes local `appsettings*.json` files. Supply a nonempty `ConnectionStrings__Wawi` at startup. The demo uses in-memory data, so a placeholder works.

```sh
docker build -t jtldemo:local .
docker run -d --name jtldemo -p 127.0.0.1:8080:8080 -e ConnectionStrings__Wawi=local-demo jtldemo:local
```

Check Docker's health status. If it reads `starting`, repeat the command after 10 seconds. The probe uses Alpine's built-in `wget` to request `/healthz` inside the container.

```sh
docker inspect --format '{{.State.Health.Status}}' jtldemo
```

Once it reads `healthy`, verify the process user and the published HTTP port. In Windows PowerShell, use `curl.exe` for these requests.

```sh
docker exec jtldemo id -u
curl -fsS http://127.0.0.1:8080/healthz
curl -fsS http://127.0.0.1:8080/api/stats
```

Expect a nonzero UID, `{"status":"ok"}`, and `{"value":42}`, respectively. The Linux host also serves `/api/items`, `/api/customers`, and `/api/_config`. Requests for `/api/printers` and `/api/documents/1/preview` return HTTP 404 on Linux. On Windows those routes return a JSON list of installed printers and a PNG preview, respectively.

If startup or a probe fails, inspect `docker logs jtldemo` and `docker inspect --format '{{json .State.Health}}' jtldemo`. To stop and remove the demo, run `docker rm -f jtldemo`.

## Publish and run an image

GitHub Actions builds and smoke-tests the Linux image on Ubuntu and runs the Windows tests on Windows. Once both jobs pass, a push to `main` or `moving-to-linux/codex` publishes the tested image to `ghcr.io/tungtrungvn/jtldemo` with the tag `sha-<full-commit-sha>`. Pull requests and pushes to other branches run the checks only. Publishing a GitHub Release also publishes the commit tag. [GitHub Actions workflow](../.github/workflows/linux-container.yml)

To pull the image for the commit currently checked out after its publish job succeeds, run:

```sh
docker pull "ghcr.io/tungtrungvn/jtldemo:sha-$(git rev-parse HEAD)"
```

Set `IMAGE` to the required commit tag. For a private package, sign in to GHCR with an account that has read access first. To roll back, use the commit tag from the previous successful release. [GHCR authentication](https://docs.github.com/en/packages/working-with-a-github-packages-registry#authenticating-to-the-container-registry)

```sh
IMAGE='ghcr.io/tungtrungvn/jtldemo:sha-<full-commit-sha>'
docker pull "$IMAGE"
docker run -d --name jtldemo-release -p 127.0.0.1:8080:8080 -e ConnectionStrings__Wawi=local-demo "$IMAGE"
curl -fsS --retry 10 --retry-connrefused --retry-delay 1 http://127.0.0.1:8080/healthz
docker rm -f jtldemo-release
```

A healthy release returns `{"status":"ok"}`.
