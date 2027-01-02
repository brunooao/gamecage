using UnityEngine;

// Leva a imagem 3D em escala até a tela.
public class Presenter : MonoBehaviour
{
    public Post Source;

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        var picture = Source ? Source.Scaled : null;
        if (!picture) { Graphics.Blit(source, destination); return; }
        if (Dlss.Active && Source.Depth)
        {
            // A saída do pós-processamento fica no alvo da câmera; o DLSS amplia a partir dele.
            var upscaled = Dlss.Upscale(picture, Source.Depth, Source.Motion, destination ? destination.width : Screen.width, destination ? destination.height : Screen.height, Source.Jitter);
            if (upscaled) { Graphics.Blit(upscaled, destination); return; }
        }
        Graphics.Blit(picture, destination);
    }
}
