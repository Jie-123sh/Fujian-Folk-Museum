namespace ShanhaiBamin.EditorTools
{
    /// <summary>
    /// 全馆声音总闸：12/15 先把所有声音关掉，之后一层一层加回来。
    ///
    /// 为什么集中成一个文件：声音是分四五个地方生成的（厅底噪与走廊雨声在
    /// SceneBuilder、器物音效在 HallArtifacts、开馆磬在 IntroBuilder、配乐在
    /// BuildMusicDirector）。要试「只留器物音效」这种组合，分别在四个文件里改
    /// 会漏、会互相打架，改完也说不清当时是哪一版。现在只动这里，然后重建一次。
    ///
    /// 关掉时**不删对象**，只把音量压到 0（磬的主音也关）：SceneAudit 要求
    /// IntroBell 必须有 AudioSource 且挂着 clip，器物音源同理，删掉对象审计会红。
    /// 所以这五个开关只管「响不响」，重建后场景结构保持一致。
    /// </summary>
    internal static class SceneAudioSwitches
    {
        /// <summary>厅内底噪：门厅 amb_intro / 山厅 amb_wind / 茶厅 amb_fire / 厝厅 amb_crowd / 海厅 amb_sea。</summary>
        internal const bool HallAmbience = false;

        /// <summary>走廊雨声 amb_rain，六条走廊各一条。</summary>
        internal const bool CorridorRain = false;

        /// <summary>器物走近才响的音效 z1_* / z2_* / z3_* / z4_*（14 件）。</summary>
        internal const bool ArtifactSfx = true;

        /// <summary>进门三声磬 z0_bell。</summary>
        internal const bool IntroBell = true;

        /// <summary>器物拟音的全局增益：单条已在 0.38~0.5，再乘这个系数把整体压下来。</summary>
        internal const float SfxGain = 0.7f;

        /// <summary>全馆连续配乐（MusicDirector，music_a/b/c）。</summary>
        internal const bool Music = true;
    }
}