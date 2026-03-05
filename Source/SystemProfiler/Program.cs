using Erdmier.SystemProfiler.Commands.Profile;

CommandApp<ProfileCommand> app = new();

app.Configure(config =>
{
    config.Settings.ApplicationName    = "system-profiler";
    config.Settings.ApplicationVersion = "0.1.0";
});

return app.Run(args);
