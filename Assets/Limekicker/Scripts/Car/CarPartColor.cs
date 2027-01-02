using UnityEngine;

/// <summary>
/// Registers a mesh renderer by part type with the color painter above it in the hierarchy.
/// </summary>
public class CarPartColor : MonoBehaviour
{
    [SerializeField] private ColorType partColorType;

    private void Awake()
    {
        GetComponentInParent<CarColorPainter>().AddCarPart(partColorType, GetComponent<MeshRenderer>());
    }
}
