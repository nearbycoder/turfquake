using System;
using UnityEditor;
using UnityEngine;

namespace Turfquake.Editor
{
    public sealed class ImportArt : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/",StringComparison.Ordinal) && assetPath!="Assets/Icon.png") return;
            var t=(TextureImporter)assetImporter;
            string label=System.IO.Path.GetFileNameWithoutExtension(assetPath);
            t.textureType=TextureImporterType.Default;
            t.npotScale=TextureImporterNPOTScale.None;
            t.maxTextureSize=label=="Field"?4096:2048;
            t.alphaIsTransparency=label=="Print" || label=="Kit" || label=="Bolt";
            t.wrapMode=label=="Fibers" || label=="Crowd" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.mipmapEnabled=label!="Cover" && label!="Icon";
            t.filterMode=t.mipmapEnabled?FilterMode.Trilinear:FilterMode.Bilinear;
            t.anisoLevel=label=="Field"?8:2;
            t.textureCompression=label=="Crowd"||label=="Fibers" ? TextureImporterCompression.CompressedHQ:TextureImporterCompression.Uncompressed;
            if (label=="Field")
            {
                var d=t.GetDefaultPlatformTextureSettings();
                d.format=TextureImporterFormat.R8;
                t.SetPlatformTextureSettings(d);
            }
        }
    }
}
