using UnityEngine;

public class WorldLabel : MonoBehaviour
{
    TextMesh textMesh;
    Transform cam;

    public static WorldLabel Create(Transform parent, string text, Color color, float yOffset = 2f, float charSize = 0.12f)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, yOffset, 0);

        var label = go.AddComponent<WorldLabel>();
        label.textMesh = go.AddComponent<TextMesh>();
        label.textMesh.text = text;
        label.textMesh.color = color;
        label.textMesh.fontSize = 48;
        label.textMesh.characterSize = charSize;
        label.textMesh.anchor = TextAnchor.MiddleCenter;
        label.textMesh.alignment = TextAlignment.Center;
        label.textMesh.fontStyle = FontStyle.Bold;

        var mr = go.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.sortingOrder = 10;

        return label;
    }

    void LateUpdate()
    {
        if (cam == null)
        {
            var mainCam = Camera.main;
            if (mainCam != null) cam = mainCam.transform;
            else return;
        }

        transform.rotation = cam.rotation;
    }

    public void SetText(string text)
    {
        if (textMesh != null) textMesh.text = text;
    }

    public void SetColor(Color color)
    {
        if (textMesh != null) textMesh.color = color;
    }
}
