using UnityEngine;

public class BowlingPin : MonoBehaviour
{
    [SerializeField] public Material fallMat;
    public Material defaultMat;
    private Vector3 initialUp;
    private float minimumFallAngle = 45f;
    private MeshRenderer meshRenderer;

    void Awake()
    {
        initialUp = transform.up;
        meshRenderer = GetComponent<MeshRenderer>();
        defaultMat = meshRenderer.sharedMaterial;
    }

    public void SetFallAngle(float angle)
    {
        minimumFallAngle = angle;
    }

    // Update is called once per frame
    void Update()
    {
        if (Vector3.Angle(transform.up, initialUp) >= minimumFallAngle)
        {
            if (meshRenderer.sharedMaterial != fallMat)
                meshRenderer.sharedMaterial = fallMat;
        }
        else
        {
            if (meshRenderer.sharedMaterial != defaultMat)
                meshRenderer.sharedMaterial = defaultMat;
        }
    }
}
