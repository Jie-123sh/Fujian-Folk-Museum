using UnityEditor;
using UnityEngine;

namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 资源导入的默认设置。
    ///
    /// 这些值 Unity 不会自动给对，而错了之后表现很隐蔽：
    /// 环境声用默认的 DecompressOnLoad 会整段解压进内存，
    /// 六段加起来几十兆，Quest 上直接吃掉大半预算，而且不报错。
    ///
    /// 注意 2022.3 的 API：AudioImporter.loadType 已废弃，
    /// loadType 与 preloadAudioData 都搬到 defaultSampleSettings 里，
    /// 且类型是 UnityEngine.AudioClipLoadType（不是旧版的 AudioImporterLoadType）。
    /// </summary>
    public class ResourceImportRules : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/"))
            {
                return;
            }
            var importer = (AudioImporter)assetImporter;

            importer.defaultSampleSettings = new AudioImporterSampleSettings
            {
                // 环境声都是循环底噪，统一按流式加载：只有播放时才从磁盘读。
                // 代价是首次播放有极短延迟，对循环底噪无影响。
                loadType = AudioClipLoadType.Streaming,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = 0.6f,

                // 不用 OptimizeSampleRate：它会按内容自动降采样，
                // 表现是 48 kHz 的源在运行时变成 11 kHz，音质发闷，
                // 而且各段采样率不一致，排查时容易误判成素材有问题
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate
            };
        }

        /// <summary>
        /// 程序生成的贴图走单独一条规则：
        /// - 远景图（海天、天井天空）：长渐变最怕块压缩，走不压缩、无 mipmap、Clamp；
        /// - Seamless_* 平铺贴图（C1）：必须 Repeat + mipmap，否则铺开后边缘接不上、
        ///   远处还会闪烁。用文件名前缀区分两类，规则才不会互相打架。
        /// </summary>
        void OnPreprocessTexture()
        {
            if (assetPath.Contains("/Art/Textures/Murals/"))
            {
                // 环绕壁画：一张 5.8:1 的长卷绕满圆厅一圈（37.7 m 周长）。
                // 默认 2048 上限会把它压掉近一半，近墙看字口发糊；开 mipmap、
                // 三线性 + 各向异性，远看横向的栏杆线条才不闪。
                var mural = (TextureImporter)assetImporter;
                mural.textureType = TextureImporterType.Default;
                mural.npotScale = TextureImporterNPOTScale.None;
                mural.maxTextureSize = 4096;
                mural.mipmapEnabled = true;
                mural.wrapMode = TextureWrapMode.Repeat;
                mural.anisoLevel = 4;
                mural.textureCompression = TextureImporterCompression.Compressed;
                return;
            }

            if (!assetPath.Contains("/Art/Textures/Generated/"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;

            string fileName = System.IO.Path.GetFileName(assetPath);
            if (fileName.StartsWith("Seamless_"))
            {
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
            else
            {
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
        }
    }
}
