using Erdmier.SystemProfiler.Commands.Profile;

CommandApp<ProfileCommand> app = new();

app.Configure(config =>
{
    config.Settings.ApplicationName    = "System Profiler";
    config.Settings.ApplicationVersion = "0.1.0";
});

return app.Run(args);
