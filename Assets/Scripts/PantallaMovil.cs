using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mantiene la UI con forma de móvil en vertical:
/// - Pantalla vertical: la app ocupa toda la pantalla, estirada a lo alto.
/// - Pantalla horizontal (p. ej. la vista Game apaisada): la app se muestra como un
///   móvil centrado con la altura completa, sin aplastarse.
/// Funciona también en modo edición (Scene/Game).
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(CanvasScaler))]
public class PantallaMovil : MonoBehaviour
{
    public RectTransform telefono;
    public float anchoReferencia = 390f;
    public float altoReferencia = 884f;
    [Tooltip("Si ancho/alto de la pantalla supera este valor se considera horizontal")]
    [Range(0.5f, 1.2f)] public float aspectoMaxVertical = 0.75f;

    CanvasScaler scaler;
    RectTransform canvasRT;

    void OnEnable()
    {
        scaler = GetComponent<CanvasScaler>();
        canvasRT = (RectTransform)transform;
    }

    void Update() => Ajustar();

    void Ajustar()
    {
        if (!scaler || !canvasRT || !telefono) return;
        var r = canvasRT.rect;
        if (r.width <= 0f || r.height <= 0f) return;

        bool vertical = r.width / r.height <= aspectoMaxVertical;

        // Vertical: ancho fijo (390) y la altura sobrante estira la pantalla.
        // Horizontal: alto fijo (884) para que nada se aplaste.
        float match = vertical ? 0f : 1f;
        if (!Mathf.Approximately(scaler.matchWidthOrHeight, match)) scaler.matchWidthOrHeight = match;

        Vector2 aMin, aMax, size;
        if (vertical)
        {
            aMin = Vector2.zero; aMax = Vector2.one; size = Vector2.zero;
        }
        else
        {
            aMin = new Vector2(0.5f, 0f); aMax = new Vector2(0.5f, 1f);
            size = new Vector2(Mathf.Min(r.width, r.height * anchoReferencia / altoReferencia), 0f);
        }

        if (telefono.anchorMin != aMin) telefono.anchorMin = aMin;
        if (telefono.anchorMax != aMax) telefono.anchorMax = aMax;
        if (telefono.pivot != new Vector2(0.5f, 0.5f)) telefono.pivot = new Vector2(0.5f, 0.5f);
        if (telefono.anchoredPosition != Vector2.zero) telefono.anchoredPosition = Vector2.zero;
        if ((telefono.sizeDelta - size).sqrMagnitude > 0.01f) telefono.sizeDelta = size;
    }
}
