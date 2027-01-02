using UnityEngine;

// Leva a imagem 3D em escala até a tela.
public class Presenter : MonoBehaviour
{
    public Post Source;

    void OnRenderImage(RenderTexture source, RenderTexture destination) =>
        Graphics.Blit(Source && Source.Scaled ? Source.Scaled : source, destination);
}
