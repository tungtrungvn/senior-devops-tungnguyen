**Agent:** Codex\
**Model:** GPT-6.2 Sol

## Key prompts

- Read and understand code structure of project JtlDemo.
- List out existing modules, files, and which ones are sticked into Windows (need Windows to work), and which ones can be decoupled from Windows and moved to Linux.
- Read files @instructions.md and @app/README.md and suggest a detailed plan and code structure for moving project to Linux container.
- Main application code should be splited into two parts:
  - Windows: keep the same functionality, works as normal.
  - Linux: includes the false coupling modules.
- Tests also split into two parts, for Windows and Linux, make sure all api endpoints work correctly.
- Keep common code between Windows and Linux in shared classes, libraries.
- Key decisions and trade-offs: how you found and cut the coupling, what you kept in the Windows supplement and why, how config and secrets are handled, and what would change for a real Azure production setup (self-hosted runners, secret storage, registry, observability).
- What telemetry, metrics, and alerting you would add, and why ?
- What you left out of the Linux image and how you would serve those Windows-only capabilities in a cloud world ?
- A short reflection:
  - Observability: what telemetry, metrics, and alerting you would add, and why.
  - The exclusion list: what you left out of the Linux image and how you would serve those Windows-only capabilities in a cloud world.
- How to serve Windows-only capabilities in a cloud world.
- Self-hosted runners in Azure Cloud for saving cost.

Output the result to PLAN.md

---

Base on @PLAN.md,

- Refactor the code, keep the code clear and easy to understand.
- Build and run tests to make sure all api endpoints work correctly.

---

Add a Dockerfile to build a Linux-based Docker image for running JtlDemo.Rest.Host.Linux.\
Ensure the Docker image follows container hygiene best practices: Multi-stage build, small image, non-root, pinned base, a working healthcheck.\
Include the necessary configuration and instructions to build, run, and verify that the container works correctly.

---

Read and understand the source code.\
Add a GitHub Actions workflow that builds, tests, and publishes the image for Linux container

---

Base current code structure of project JtlDemo, generate a RunBook.md, includes:

- How to pull source code from repository (<https://github.com/tungtrungvn/senior-devops-tungnguyen>)
- How to build and test application at local with running tests,
- How to build, run Linux container at local
- How to run start GitHub Actions CI, build, test and publish image to GHCR (GitHub Container Registry)
- How to publish and rollback the image using GitHub and GHCR
- And other information that necessary for beginners

Step by step, and clear
