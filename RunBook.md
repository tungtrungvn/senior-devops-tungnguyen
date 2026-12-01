# JtlDemo runbook

JtlDemo is a .NET 8 REST API. The Linux container serves health, configuration, items, customers, and stats. The Windows host also serves document previews and printers. The demo uses in-memory data. A nonempty placeholder is sufficient for its required Wawi connection string.

## 1. Get the source

If you already have the populated project, open its root directory. For a local container build, go directly to [section 4](#4-build-and-run-the-linux-container-locally). The .NET SDK is only needed for the source builds and tests in sections 2 and 3.

1. For a fresh checkout, install Git and clone the published repository. The checkout setting preserves the Bash smoke test's LF line endings on Windows.

   ```sh
   git clone -c core.autocrlf=input https://github.com/tungtrungvn/senior-devops-tungnguyen.git
   cd senior-devops-tungnguyen
   git status -sb
   ```

2. Look for the root `Dockerfile`, the solution at `app/JtlDemo.sln`, and the CI file at `.github/workflows/linux-container.yml`. Run the remaining commands from this directory. The host projects live under `app/src` and their tests under `app/tests`. [Application layout](app/README.md)

3. To update an existing checkout of the published main branch, finish or save your local edits first, then run these commands.

   ```sh
   git switch main
   git pull --ff-only origin main
   ```

**If Git says the repository is empty**, use the populated project directory for local work. A maintainer can publish the first commit from that directory. Check that the branch is `main` and that `origin` points to the intended repository. Review the staged list for the runbook, source, tests, Dockerfile, and workflow. Stage any missing intended files by name before committing.

```sh
git status --short --branch
git remote -v
git add RunBook.md
git diff --cached --name-only
```

When the staged list is complete, publish it to start the first CI run.

```sh
git commit -m "Add JtlDemo application and Linux container workflow"
git push -u origin main
```

## 2. Build and run the tests locally

Install the .NET 8 **SDK** for your OS. Run `dotnet --list-sdks` and look for an `8.0.x` entry. The first restore downloads packages from NuGet. The tests start their own host and supply their own configuration. [Download the .NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)

**On Windows**, build the whole solution in PowerShell, then run the Windows-host suite to match the Windows CI job.

```powershell
dotnet restore app/JtlDemo.sln
dotnet build app/JtlDemo.sln -c Release --no-restore
dotnet test app/tests/JtlDemo.Windows.Tests -c Release --no-build
```

Expect 8 passing tests. For an optional check of both host suites on Windows, run `dotnet test app/JtlDemo.sln -c Release --no-build` after the solution build.

**On Linux or macOS**, restore the Linux test project. It references the portable host and shared projects, so one restore covers their dependencies. The build command then compiles those projects, and the test command runs the Linux-host suite. Restoring `app/JtlDemo.sln` would also include the Windows projects.

```sh
dotnet restore app/tests/JtlDemo.Linux.Tests
dotnet build app/tests/JtlDemo.Linux.Tests -c Release --no-restore
dotnet test app/tests/JtlDemo.Linux.Tests -c Release --no-build
```

Expect 6 passing tests for the portable host.

## 3. Run the API from source

1. Set the demo configuration in the terminal that will start the app. In PowerShell, run `$env:ConnectionStrings__Wawi = 'local-demo'`. In Bash, run `export ConnectionStrings__Wawi=local-demo`. The double underscore maps to the .NET setting `ConnectionStrings:Wawi`.
2. Start the portable host on a known local port.

   ```sh
   dotnet run --project app/src/JtlDemo.Linux/JtlDemo.Rest.Host.Linux -c Release --no-launch-profile -- --urls http://127.0.0.1:5080
   ```

3. Wait for the listening message. In a browser, open `http://127.0.0.1:5080/healthz` and expect `{"status":"ok"}`. Open `http://127.0.0.1:5080/api/stats` and expect `{"value":42}`. Press **Ctrl+C** in the server terminal to stop it.
4. To exercise the Windows features on Windows, repeat step 2 with `--project app/src/JtlDemo.Windows/JtlDemo.Rest.Host.Windows`. Visit `/api/documents/1/preview` for a PNG or `/api/printers` for the local printer list.

## 4. Build and run the Linux container locally

1. Start Docker Engine or Docker Desktop. On Windows, use Linux containers. Run `docker info --format '{{.OSType}}'` and expect `linux`. Use a machine that can run `linux/amd64` images, either natively or through emulation. [Install Docker](https://docs.docker.com/get-started/get-docker/)
2. Build from the repository root. The final dot gives Docker access to `app/src`. The Dockerfile publishes the Linux host and runs it as a non-root user on port 8080. [Dockerfile](Dockerfile)

   ```sh
   docker build --platform linux/amd64 -t jtldemo:local .
   ```

3. Run the same smoke test as CI. Use Bash on Linux, macOS, or a Docker-enabled WSL distribution on Windows, with `curl` installed. The script starts a temporary container, waits for healthy status, checks the user ID and HTTP responses, then removes that container. Success means the command exits with code 0. [Smoke-test script](.github/scripts/test-linux-image.sh)

   ```bash
   DOCKER_DEFAULT_PLATFORM=linux/amd64 bash .github/scripts/test-linux-image.sh jtldemo:local
   ```

4. Start a container you can explore. The port mapping makes it reachable on your machine at `127.0.0.1:8080`. Supply the connection string at startup because the image excludes local settings files.

   ```sh
   docker run -d --name jtldemo-local --platform linux/amd64 -p 127.0.0.1:8080:8080 -e ConnectionStrings__Wawi=local-demo jtldemo:local
   docker inspect --format '{{.State.Health.Status}}' jtldemo-local
   ```

5. If the status is `starting`, check again after 10 seconds. Once it is `healthy`, open the following paths under `http://127.0.0.1:8080`.

   | Path | Expected result |
   | --- | --- |
   | `/healthz` | HTTP 200 and `{"status":"ok"}` |
   | `/api/_config` | `{"configured":true}` |
   | `/api/items`, `/api/customers` | JSON lists of demo records |
   | `/api/stats` | `{"value":42}` |
   | `/api/printers`, `/api/documents/1/preview` | HTTP 404 on the Linux host |

6. When finished, release port 8080 for the published image.

   ```sh
   docker stop jtldemo-local
   docker rm jtldemo-local
   ```

## 5. Start and monitor GitHub Actions

GitHub runs the **Linux container** workflow in response to these events. Its triggers determine when the publish job runs. [Workflow definition](.github/workflows/linux-container.yml)

| Event | Build and test | Publish to GHCR after both test jobs pass |
| --- | --- | --- |
| Push a commit to a feature branch | Yes | Skipped |
| Open or update a pull request | Yes | Skipped |
| Push or merge into `main` or `moving-to-linux/codex` | Yes | Yes |
| Publish a GitHub Release | Yes | Yes |
| Push only a Git tag or save a release draft | No run for this event | No |

1. To try CI, create a branch with `git switch -c ci-check`. Make an intended edit, for example to `RunBook.md`, then stage, commit, and push it.

   ```sh
   git add RunBook.md
   git commit -m "Clarify JtlDemo run instructions"
   git push -u origin ci-check
   ```

2. Open the repository on GitHub, choose **Actions → Linux container**, and select the run for your commit. If Actions is disabled, a repository administrator can enable it under **Settings → Actions → General**. This workflow starts from the events above. A **Run workflow** button requires a `workflow_dispatch` trigger. [GitHub manual workflow documentation](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)
3. Open **Test Linux host and image** to see the .NET test results, `linux/amd64` image build, and smoke test. Open **Test solution on Windows** to see the Windows-host test results. For a failure, expand the first failed step to read its output. Pushing a fix starts another run.
4. Open a pull request into `main`. Once reviewed and merged, follow the new **push** run on `main`. On a publishing event, the Linux job saves its tested image as the `linux-image` artifact. **Publish tested image to GHCR** waits for both test jobs, downloads that artifact, and pushes the same image using the built-in `GITHUB_TOKEN` with `packages: write`.

## 6. Publish a release and run the GHCR image

1. A successful push run on either publishing branch already publishes an image. To publish through a GitHub Release, open **Releases → Draft a new release**. Choose an existing tag on the intended commit, or create a new tag and select the intended target. Enter a title and choose **Publish release**.
2. Open the release event under **Actions → Linux container**. Wait for **Publish tested image to GHCR** to succeed. Open its **Push image** log and record the image tag and the registry digest printed by Docker. You can also find the version under **Packages → jtldemo** on the repository or package owner's GitHub page.
3. Use the exact image reference. For this repository it is `ghcr.io/tungtrungvn/jtldemo:sha-<full-commit-sha>`. The workflow creates only that commit tag, including for a release named `v1.0.0`. Forks publish under the lowercase fork owner's name. A commit SHA identifies the source revision. An image digest such as `sha256:…` identifies the exact published image. Keep the digest for each working deployment.
4. Public images allow anonymous pulls. For a private package, use an account with package read access. Run `docker login ghcr.io -u YOUR_GITHUB_USERNAME` and paste a personal access token **(classic)** with `read:packages` at the password prompt. Authorize the token for SSO if your organization requires it. [GitHub Container Registry authentication](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-container-registry)
5. From the repository root in **Bash** on the Docker host, enter the image by digest, for example `ghcr.io/tungtrungvn/jtldemo@sha256:<digest>`. Replace `<digest>` with the 64 hexadecimal characters from the **Push image** log. Keep this shell open for the deployment. Continue only if the pull and smoke test both succeed.

   ```bash
   read -r -p "Published image by digest: " IMAGE
   docker pull --platform linux/amd64 "$IMAGE" &&
     DOCKER_DEFAULT_PLATFORM=linux/amd64 bash .github/scripts/test-linux-image.sh "$IMAGE"
   ```

6. For a first deployment, free port 8080 (section 4, step 6) and start the service below. If `jtldemo` is already serving, go to section 7, step 2 with the tested `IMAGE` still set.

   ```bash
   docker run -d --name jtldemo --platform linux/amd64 -p 127.0.0.1:8080:8080 -e ConnectionStrings__Wawi=local-demo "$IMAGE"
   ```

   Verify the running service using section 7, step 3, and record its digest for rollback.

## 7. Replace the running container or roll back

1. **For rollback**, use section 6, step 5 with the digest recorded for the last working deployment. **For an update**, use the new digest tested in that step. The smoke test uses a temporary port, so the current service can keep running until the replacement is ready.
2. In the same Bash shell, retain the current container, stop it to free port 8080, and start the tested image. Choose an unused backup name. For a customized deployment, carry forward its port, environment, network, and volume settings.

   ```bash
   BACKUP=jtldemo-before-replace
   docker image inspect "$IMAGE" >/dev/null &&
     docker rename jtldemo "$BACKUP" &&
     docker stop "$BACKUP" &&
     docker run -d --name jtldemo --platform linux/amd64 -p 127.0.0.1:8080:8080 -e ConnectionStrings__Wawi=local-demo "$IMAGE"
   ```

3. Check the running image and Docker health. Expect the reference in `$IMAGE` and the status `healthy`. If it reads `starting`, repeat the inspect command after 10 seconds. Then verify that the published port returns `{"status":"ok"}` and `{"value":42}`.

   ```bash
   docker inspect --format '{{.Config.Image}} {{.State.Health.Status}}' jtldemo
   curl -fsS --retry 10 --retry-connrefused --retry-delay 1 http://127.0.0.1:8080/healthz
   curl -fsS http://127.0.0.1:8080/api/stats
   ```

4. **After successful validation**, record the deployed digest. When you are ready to discard the stopped backup, run `docker rm "$BACKUP"`.
5. **If the new container fails after the backup was stopped**, use `docker ps -a` to identify the backup and any failed replacement. If Docker created the replacement, inspect `docker logs jtldemo` and remove that replacement with `docker rm -f jtldemo`. Restore the backup below. Repeat step 3 using the restored container's original image reference as the expected value.

   ```bash
   docker rename "$BACKUP" jtldemo && docker start jtldemo
   ```

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Startup says `Missing connection string 'Wawi'.` | Set the nonempty `ConnectionStrings__Wawi` variable in the launching shell or pass it with `docker run -e`. Recreate an incorrectly configured container. |
| Docker cannot connect to its daemon | Start Docker and repeat `docker info`. For WSL, enable Docker Desktop integration for that distribution. |
| Bash reports an invalid option on the smoke test's `set -euo pipefail` line | Check `git ls-files --eol .github/scripts/test-linux-image.sh`. If it shows `w/crlf`, save the script with LF line endings and rerun it. |
| Port 8080 or a container name is in use | Use `docker ps -a` to identify the container. Stop your earlier demo or pick a new name and host port, such as `-p 127.0.0.1:8081:8080`. Use that port for HTTP checks. |
| Container exits or stays unhealthy | Run `docker logs NAME` and `docker inspect --format '{{json .State.Health}}' NAME`, substituting the container name. |
| GHCR reports `denied` | For a pull, check the account's package access and token scope. For a workflow push, check the publish job's package permission and the repository's write access under the package's **Manage Actions access** settings. |
| Pull reports `manifest unknown` | Check that the publish job succeeded and use the full `sha-…` tag from its run. A short SHA, `latest`, or the GitHub release name does not identify an image published by this workflow. |




