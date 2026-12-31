using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Controllers;
using System.Xml.Linq;

public class SitemapService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IActionDescriptorCollectionProvider _actionDescriptorCollectionProvider;

    public SitemapService(IHttpContextAccessor httpContextAccessor, IActionDescriptorCollectionProvider actionDescriptorCollectionProvider)
    {
        _httpContextAccessor = httpContextAccessor;
        _actionDescriptorCollectionProvider = actionDescriptorCollectionProvider;
    }

    public string GenerateSitemap()
    {
        var baseUrl = $"{_httpContextAccessor.HttpContext.Request.Scheme}://{_httpContextAccessor.HttpContext.Request.Host}";
        var sitemapNamespace = XNamespace.Get("http://www.sitemaps.org/schemas/sitemap/0.9");

        // Get Controller Routes (including areas)
        var routes = _actionDescriptorCollectionProvider.ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Select(ad =>
            {
                var area = ad.RouteValues.ContainsKey("area") ? ad.RouteValues["area"] : null;
                var controller = ad.RouteValues["controller"];
                var action = ad.RouteValues["action"];

                if (string.IsNullOrEmpty(controller) || string.IsNullOrEmpty(action))
                    return null;

                // Build route path, considering areas
                var path = area != null
                    ? $"{area}/{controller}/{action}"
                    : $"{controller}/{action}";

                return path;
            })
            .Where(route => !string.IsNullOrEmpty(route) && !route.Contains("{")) // Ignore dynamic routes
            .Select(route => $"{baseUrl.TrimEnd('/')}/{route.TrimStart('/')}")
            .Distinct()
            .ToList();

        var urlset = new XElement(sitemapNamespace + "urlset",
            routes.Select(url => new XElement(sitemapNamespace + "url",
                new XElement(sitemapNamespace + "loc", url),
                new XElement(sitemapNamespace + "lastmod", DateTime.UtcNow.ToString("yyyy-MM-dd")),
                new XElement(sitemapNamespace + "changefreq", "weekly"),
                new XElement(sitemapNamespace + "priority", "0.8"))));

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), urlset);
        return doc.ToString();
    }
}
