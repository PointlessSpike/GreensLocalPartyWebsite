namespace GreensLocalPartyWebsite.Authentication;

public class KeycloakAuthenticationOptions
{
    public string Authority { get; set; } = string.Empty;
    public string PublicAuthority { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public bool RequireHttpsMetadata { get; set; } = true;
    public string AccountManagementUrl =>
        IsConfigured ? $"{Authority.TrimEnd('/')}/account" : string.Empty;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Authority) &&
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ClientSecret);
}
