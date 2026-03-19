using SalesAnalysisETL.Application;
using SalesAnalysisETL.Application.DTOs.Extraction;
using SalesAnalysisETL.Persistence;
using SalesAnalysisETL.WorkerServiceDW;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<WorkerOptions>(builder.Configuration.GetSection(WorkerOptions.SectionName));
builder.Services.Configure<ExtractionSourceOptions>(builder.Configuration.GetSection(ExtractionSourceOptions.SectionName));

builder.Services.AddApplicationServices();
builder.Services.AddPersistenceServices(builder.Configuration);

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
