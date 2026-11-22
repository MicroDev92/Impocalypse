using UnityEngine;

/// <summary>
/// Makes a blighted tile's pall breathe: its opacity swells and fades slowly, so a
/// blight reads as something alive on the board rather than a dark square. Each
/// tile starts at a slightly different point, so a block does not pulse in lockstep.
/// </summary>
public class BlightMarker : MonoBehaviour
{
    private const float Period = 2.4f;
    private SpriteRenderer _renderer;
    private float _offset;

    private void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
        _offset = Random.value * Period;
    }

    private void Update()
    {
        if (_renderer == null || !_renderer.enabled) return;
        float wave = 0.5f + 0.5f * Mathf.Sin((Time.time + _offset) / Period * Mathf.PI * 2f);
        var c = _renderer.color;
        c.a = Mathf.Lerp(0.5f, 0.72f, wave);
        _renderer.color = c;
    }
}
