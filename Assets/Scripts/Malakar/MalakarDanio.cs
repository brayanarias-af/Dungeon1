using System.Collections.Generic;
using UnityEngine;

public interface IMalakarDanable
{
    void RecibirDanio(int cantidad);
}

public static class MalakarDanio
{
    public static void Area(Vector2 centro, float radio, LayerMask capas, int cantidad)
    {
        var afectados = new HashSet<IMalakarDanable>();
        foreach (Collider2D col in Physics2D.OverlapCircleAll(centro, radio, capas))
        {
            var objetivo = col.GetComponentInParent<IMalakarDanable>();
            if (objetivo != null && afectados.Add(objetivo))
                objetivo.RecibirDanio(cantidad);
        }
    }
}
