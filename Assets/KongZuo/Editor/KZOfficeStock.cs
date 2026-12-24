using UnityEditor;
using UnityEngine;

namespace KongZuo.EditorArt
{
    // The exported print includes a sepia paper layer. Separate the ink at texture
    // import so the HUD and the held model use the same unaged 2004 stationery.
    internal sealed class KZOfficeStock : AssetPostprocessor
    {
        const string Sheet="Assets/KongZuo/Art/MainlineProps/Prints/evidence.worksheet_front.png";

        void OnPostprocessTexture(Texture2D texture)
        {
            if(assetPath!=Sheet) return;
            var pixels=texture.GetPixels32();
            int w=texture.width,h=texture.height;
            for(int i=0;i<pixels.Length;i++)
            {
                Color32 p=pixels[i];
                int x=i%w,y=i/w;
                int margin=Mathf.Min(Mathf.Min(x,w-1-x),Mathf.Min(y,h-1-y));
                // The original has an empty outer margin with a dark vignette.
                // Use green for coverage of both carbon ink and vermilion marks.
                float edge=Mathf.Clamp01((float)margin/Mathf.Min(w,h)*12f);
                float threshold=Mathf.Lerp(126,181,edge);
                float ink=Mathf.Clamp01((threshold-p.g)/132f);
                ink*=Mathf.SmoothStep(0,1,Mathf.Min(1f,ink*10f))*Mathf.SmoothStep(0,1,edge*2f);
                float red=Mathf.Clamp01((p.r-p.g-25f)/65f);
                float fibre=(p.g-220f)*.00015f;
                var stock=new Color(.959f+fibre,.957f+fibre,.937f+fibre);
                var pigment=Color.Lerp(new Color(.11f,.115f,.12f),new Color(.67f,.12f,.085f),red);
                pixels[i]=Color.Lerp(stock,pigment,ink);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,false);
        }
    }
}
