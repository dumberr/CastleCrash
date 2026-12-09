using UnityEngine;

/// <summary>Materialul unui corp, folosit ca sa alegem sunetul de impact / spargere.</summary>
public enum SurfaceMaterial { Auto, Wood, Stone, Glass, Metal, Flesh }

public static class SurfaceMaterials
{
    /// <summary>
    /// Ghiceste materialul dupa componente si nume: inamicii dupa tip, apoi dupa numele
    /// obiectului (Block_Glass (2), Projectile_ExplosiveBarrel_1...) si, daca nu se
    /// potriveste, dupa numele materialului fizic. Materialele noi (metal, lemn armat)
    /// sunt recunoscute dupa nume.
    /// </summary>
    public static SurfaceMaterial Detect(GameObject go)
    {
        if (go == null) return SurfaceMaterial.Stone;

        var enemy = go.GetComponent<Enemy>();
        if (enemy != null)
            return enemy.Type == EnemyType.Soldier ? SurfaceMaterial.Flesh : SurfaceMaterial.Metal;

        SurfaceMaterial m = FromName(go.name);
        if (m == SurfaceMaterial.Auto)
        {
            var col = go.GetComponent<Collider2D>();
            if (col != null && col.sharedMaterial != null) m = FromName(col.sharedMaterial.name);
        }
        return m == SurfaceMaterial.Auto ? SurfaceMaterial.Stone : m;
    }

    private static SurfaceMaterial FromName(string name)
    {
        if (string.IsNullOrEmpty(name)) return SurfaceMaterial.Auto;
        string n = name.ToLowerInvariant();

        if (n.Contains("glass") || n.Contains("sticla")) return SurfaceMaterial.Glass;
        if (n.Contains("metal") || n.Contains("iron") || n.Contains("steel") || n.Contains("armor")) return SurfaceMaterial.Metal;
        if (n.Contains("wood") || n.Contains("lemn") || n.Contains("barrel") || n.Contains("plank")) return SurfaceMaterial.Wood;
        if (n.Contains("stone") || n.Contains("piatra") || n.Contains("rock") || n.Contains("base")) return SurfaceMaterial.Stone;
        return SurfaceMaterial.Auto;
    }
}
