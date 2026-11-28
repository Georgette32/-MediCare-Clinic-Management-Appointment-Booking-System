namespace MediCare.Web.Models;

/// <summary>
/// The address put into emailed links. It comes from <c>Site:PublicBaseUrl</c>, never from the request's Host header,
/// which a client can forge. Only when the setting is empty (local development) is the request's own address used.
/// </summary>
public static class PublicSiteUrl
{
    public const string ConfigurationKey = "Site:PublicBaseUrl";

    public static string Resolve(IConfiguration configuration, HttpRequest request)
    {
        var configured = configuration[ConfigurationKey]?.Trim().TrimEnd('/');
        return string.IsNullOrEmpty(configured) ? $"{request.Scheme}://{request.Host}" : configured;
    }
}
