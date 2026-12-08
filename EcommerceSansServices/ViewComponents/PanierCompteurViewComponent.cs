using Ecommerce.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.ViewComponents;

// Sans service : il faut réécrire ici la recherche du panier
public class PanierCompteurViewComponent : ViewComponent
{
    private readonly AppDbContext _context;

    public PanierCompteurViewComponent(AppDbContext context) => _context = context;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var sessionId = HttpContext.Session.GetString("PanierSessionId");
        var total = await _context.Paniers
            .Where(p => p.SessionId == sessionId)
            .SelectMany(p => p.Lignes)
            .SumAsync(l => l.Quantite);

        return View(total);
    }
}
