using System.Net;
using Taskist.Core.Domain.Settings;
using Taskist.Service;
using Taskist.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();
ServicePointManager.SecurityProtocol = SecurityProtocolType.SystemDefault;

builder.AddErrorTracking();

builder.Host.UseDefaultServiceProvider(options =>
{
	options.ValidateScopes = false;
	options.ValidateOnBuild = true;
});

builder.Services
	.AddWebContext()
	.AddHostSecurity(builder.Configuration)
	.AddDataProtectionAndSession(builder.Environment, builder.Configuration)
	.AddPersistence(builder.Configuration, builder.Environment)
	.AddApplicationCaching()
	.AddApplicationServices()
	.AddAppUrl(builder.Configuration)
	.AddApplicationSettings()
	.AddObjectMapping()
	.AddAssetPipeline()
	.AddPresentation()
	.AddAppAuthentication()
	.AddOidcSignIn(builder.Configuration)
	.AddTwoFactorSignIn(builder.Configuration)
	.AddProfiling()
	.AddBackgroundJobs(builder.Configuration, startServer: !builder.Environment.IsDevelopment());

builder.Services.AddSingleton(new Taskist.Core.Configuration.BackgroundJobMode { ServerEnabled = !builder.Environment.IsDevelopment() });
builder.Services.AddSingleton((builder.Configuration.GetSection(Taskist.Core.Configuration.ImportOptions.SectionName).Get<Taskist.Core.Configuration.ImportOptions>() ?? new Taskist.Core.Configuration.ImportOptions()).Normalize());

var app = builder.Build();

app.LogSecurityWarnings();
app.LogErrorTrackingStatus();
app.LogSingleSignOnStatus();

await GitStartup.UpgradeLegacySettingsAsync(app.Services);

app.UseApplicationPipeline();

if (!app.Environment.IsDevelopment())
{
	RecurringJobScheduler.RegisterLogPurge();
	RecurringJobScheduler.RegisterGitJobs();
	RecurringJobScheduler.RegisterImportJobs();
}

await app.RunAsync();
