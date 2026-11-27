## 1. Analyze coupling and keys decisions

- **Windows**: the code references to Windows API, and only works in Windows environment.
- **Shared**: the code can work cross-platform (Linux and Windows, MAC OS)

| File | Windows API used | Conclusion |
| --- | --- | --- |
| Modules.Windows/DocumentExportModule.cs | GDI+ (System.Drawing.Bitmap, Graphics, SystemFonts) | Windows |
| Modules.Windows/PrinterModule.cs | PrinterSettings.InstalledPrinters<br>(spooler on host) | Windows |
| Abstractions/IApiModule.cs | none | Shared |
| Rest.Server/ItemsModule.cs | none | Shared |
| Rest.Server/CustomersModule.cs | none | Shared |
| Modules.Windows/StatsModule.cs | none | Shared |
| Rest.Server/ApiModuleCatalog.cs | False coupling.<br>Not use Windows API directly, references to Windows modules (DocumentExportModule and PrinterModule) | Shared.<br>Move Windows modules to Windows part.<br>Move none-Windows modules to Shared part. |
| Rest.Server/JtlDemo.Rest.Server.csproj | False coupling.<br>Reference to Windows modules and net8.0-windows | Shared.<br>After moving Windows modules to Windows part, we can retarget to net8.0 |
| Rest.Host/Program.cs | Legacy coupling,<br>Microsoft.Win32.Registry (HKLM), EventLog.WriteEntry | Windows |
| Rest.Host/JtlDemo.Rest.Host.csproj | Legacy coupling<br>net8.0-windows, Registry + EventLog packages | Windows |
| `tests/**` | Test for Windows use net8.0-windows<br>Test for linux use net8.0 | Split into Linux tests + Windows tests |

## 2. The exclusion list:

- Left out of the Linux image:the two modules using library GDI+ which sticks into Windows environment.
  - Module DocumentExportModule (/api/documents/{id}/preview) - which uses Windows GDI+ library (System.Drawing.Bitmap, Graphics, SystemFonts)
  - Module PrinterModule (/api/printers) - also uses Windows GDI+ library, retrieves installed printers.

## 3. Serving Windows-only capabilities in a cloud world

Windows-only features (Document and Printers) need to be run in a Windows host on Cloud.

- Document module:
  - If documents are small and generating documents is fast: then DocumentModule (/api/documents/{id}/preview) can be served as normal HTTP request/response, client sends HTTP request and receive response with document.
  - If generating documents takes time, then we use async call + Azure Service Bus + Azure Blob Storage:
    - Step 1: Client send HTTP request to DocumentModule (/api/documents/{id}/preview) and receive HTTP response 200.
    - Step 2: DocumentModule generates document and upload the document to Azure Blob Storage.
    - Step 3:DocumentModule publishes event UploadedDocument to Azure Bus Service.
    - Step 4: Client listen to the event and receive the document url from event, and display the Document
- Printer module:
  - The PrintModule (/api/printers) is hosted in an Azure VM (Windows VM) connect to on-premise Printer (physical printer) through Azure VPN Gateway.Or we can use Linux VM instead of Windows VM. And other services on Cloud can make request to PrinterModule (/api/printers) as normal.
  - Or, we can use other way as using on-premise agent (hosted in a Windows/Linux - which connects to local printers), this agent will send (register) the list of local printers to the pool of PrinterModule (**[POST]**/api/printers), and this agent also get print job from queue back to local and performance printing at local.

## 4. Configuration:

- For demo or development we can store settings in appsettings.json.
- In real Azure production, we should keep the settings out of Git, by store settings in environment variables of CI/CD pipeline, or a centralized place as Azure App Configuration.

## 5. Secrets:

- Sensitive information as tokens, keys, password,...
- For demo, we can put them in appsetting.json.
- For Azure production, we should store them in a secret place as Azure Key vault.

## 6. Self-hosted runners:

- For the demo, we use local runner to deploy Linux container to local Kind, or evently deploy to Cloud.
- For Azure production:
  - We can apply 1800 minutes free / Azure DevOps organization / month for saving cost.
  - We can use self-hosted runner in local (on-premise) for saving cost.
  - Alternatively, we can use Azure Virtual Machine Scale Sets (VMSS) as self-hosted agents. Azure DevOps automatically spins up VMs when a pipeline runs and deletes them once the job finishes, for saving cost.
  - Use Windows self-hosted runner if we want to run tests for Windows modules.

## 6. Docker Container Registry

- For demo, we use GitHub Container Registry (GHCR).
- For Azure production, we can change to use Azure Container Registry (ACR)

## 7. Observability:

- Use OpenTelemetry sends the app's traces, logs and metrics to Application Insights for analytics
- Use Azure Monitor Alerts for conditions:
  - CPU usage,
  - Memory usage
  - P90 latency
  - ...

## 8. Consideration for full Linux migration:

We can totally move the whole application to Linux by removing Windows coupling, but we need to discuss more about the dependencies in real project:

- **DocumentModule (GDI+ library)**: only works in Windows, we can replace GDI+ library with other libraries that can run cross-platform as **SkiaSharp (free), Aspose.Drawing (commercial) .**
- **PrinterModule (PrinterSettings.InstalledPrinters):**
  - Instead of installing printers in Windows, we can also install printers in Linux and retrieve them using .Net.
  - Means using Linux to interact physical printers instead of using Windows.
