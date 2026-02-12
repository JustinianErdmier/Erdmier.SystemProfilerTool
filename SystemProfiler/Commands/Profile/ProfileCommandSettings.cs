namespace Erdmier.SystemProfiler.Commands.Profile;

/// <summary>Represents the settings used for configuring the <see cref="ProfileCommand" />.</summary>
/// <remarks>
///     The <c>ProfileCommandSettings</c> class is designed to hold configuration parameters related to the duration and sampling rate of a profiling operation. It also includes
///     methods for validation and managing file paths for generated profiling results.
/// </remarks>
[ UsedImplicitly ]
public sealed class ProfileCommandSettings : CommandSettings
{
    private static string s_generatedFilePath = string.Empty;

    /// <summary>Defines the directory path where the profiling results will be stored.</summary>
    /// <remarks>
    ///     This variable specifies the default location for saving profiling result files. By default, it combines the user's home directory with a subfolder named “System Profiling
    ///     Results”. The directory path ensures that all profiling outputs are stored in a consistent and organised location.
    /// </remarks>
    public static readonly string DirectoryPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path2: "System Profiling Results\\");

    /// <summary>Gets or initialises the duration of the profiling operation in seconds.</summary>
    /// <remarks>
    ///     This property specifies the total time for which the profiling operation will run. The duration is defined in seconds and must be a positive integer value. If an invalid
    ///     duration is provided, validation will fail.
    /// </remarks>
    [ CommandOption(template: "-d|--duration <SECONDS>") ]
    [ Description(description: "Total duration to sample (in seconds)") ]
    [ DefaultValue(value: 60) ]
    public int Duration { get; [ UsedImplicitly ] init; }

    /// <summary>Gets or initialises the interval between consecutive samples during the profiling operation, expressed in seconds.</summary>
    /// <remarks>
    ///     This property determines the sampling rate used within a profiling session. The value must be a positive integer and specifies the time gap in seconds between each
    ///     recorded sample. Validation will fail if the rate provided is non-positive.
    /// </remarks>
    [ CommandOption(template: "-r|--rate <SECONDS>") ]
    [ Description(description: "Interval between samples (in seconds)") ]
    [ DefaultValue(value: 2) ]
    public int Rate { get; [ UsedImplicitly ] init; }

    /// <inheritdoc />
    public override ValidationResult Validate()
    {
        if (Duration <= 0)
        {
            return ValidationResult.Error(message: "Duration must be a positive integer");
        }

        return Rate <= 0 ? ValidationResult.Error(message: "Rate must be a positive integer") : ValidationResult.Success();
    }

    /// <summary>Generates and defines the file path for storing profiling results based on the provided timestamp.</summary>
    /// <param name="generatedTime">The <see cref="DateTime" /> to be used as the basis for generating the file path. The time is formatted into the file name.</param>
    /// <returns>A <see cref="string" /> representing the full path of the generated file, including the directory and filename for storing profiling results.</returns>
    public static string DefineGeneratedFilePath(DateTime generatedTime)
    {
        s_generatedFilePath = Path.Combine(DirectoryPath, $"{generatedTime:yyyy-MM-dd HH-mm-ss}.txt");

        return s_generatedFilePath;
    }

    /// <summary>Retrieves the file path previously generated for storing profiling results.</summary>
    /// <returns>A <see cref="string" /> representing the file path of the last profiling result that was generated. If no file path has been generated, this will return an empty string.</returns>
    public static string GetGeneratedFilePath() => s_generatedFilePath;
}
