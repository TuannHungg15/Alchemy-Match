using UnityEngine;

namespace AlchemyMatch.Game
{
    public class AlchemyTheme : ScriptableObject
    {
        [Header("6 Elemental Gem Textures (Earth, Water, Fire, Wind, Lightning, Void)")]
        public Texture2D[] gemTextures = new Texture2D[6];

        [Header("UI & Booster Textures")]
        public Texture2D hammerTexture;
        public Texture2D swapTexture;
        public Texture2D pauseTexture;

        [Header("Audio Clips")]
        public AudioClip bgmClip;
        public AudioClip clickClip;
        public AudioClip matchClip;
        public AudioClip winClip;
        public AudioClip loseClip;
    }
}
