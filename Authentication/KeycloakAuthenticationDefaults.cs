namespace GreensLocalPartyWebsite.Authentication;

public static class KeycloakAuthenticationDefaults
{
    public const string Scheme = "Keycloak";
    public const string SectionName = "Authentication:Keycloak";
    public const string IdTokenClaimType = "keycloak:id_token";
}
