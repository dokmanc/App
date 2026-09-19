| Layer Name     | Roles                                  | Logging Example                                         |
| -------------- | -------------------------------------- | ------------------------------------------------------- |
| Web            | Presentation                           | Logs.cshtml,Logs.cshtml.cs                              |
| Application    | Use Case Layer. Services and Contracts | LogViewerService.cs, ILogViewerService.cs, ILogReader   |
| Infrastructure | Db and file adapters                   | CsvLogReader.cs, CsvTextFormatter.cs, LogFileOptions.cs |
| Domain         |                                        |                                                         |

