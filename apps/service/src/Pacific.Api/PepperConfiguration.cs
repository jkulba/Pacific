using Pacific.Core.Passwords;

namespace Pacific.Api;

internal static class PepperConfiguration
{
    public static PepperKeys Read(IConfiguration configuration)
    {
        var pepper = configuration.GetSection(PepperKeys.SectionName);
        return PepperKeys.Parse(
            pepper[PepperKeys.CurrentKeyIdSetting],
            pepper.GetSection(PepperKeys.KeysSetting).GetChildren().ToDictionary(key => key.Key, key => key.Value));
    }
}
