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
        /// 程序生成的远景图（海天、天井天空）走单独一条规则。
        ///
        /// 默认导入会按 2048 上限压成块压缩纹理：天空那种从浅蓝到米白的
        /// 长渐变最怕这个，压完起一圈一圈的色带，海面的细浪直接糊成一片。
        /// 这两张各占一屏，用不着 mipmap；边缘留 Clamp，别让地平线外一圈接缝。
        /// </summary>
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Art/Textures/Generated/"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
        }
    }
}
