using System;
using System.Collections.Generic;
using UnityEngine;

namespace IFLife
{
    internal static class CharacterArt
    {
        static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        static readonly string[] ReactionFiles =
        {
            "reaction_clap", "reaction_celebrate", "reaction_cheer",
            "reaction_surprised", "reaction_sad", "reaction_think"
        };
        static readonly string[] CareerFiles = { "career_employee", "career_founder", "career_graduate" };

        public static Texture2D StageEffect => Load("Effects/stage_up_8frames");
        public static Texture2D Shadow => Load("Effects/character_shadow");

        public static Texture2D Board(int avatar, int stage) => Character("Board", "idle", avatar, stage);
        public static Texture2D Portrait(int avatar, int stage) => Character("Portraits", "portrait", avatar, stage);

        public static Texture2D Reaction(string text)
        {
            int index = Array.IndexOf(RoomAuthority.Emotes, text);
            return index >= 0 ? Load("Reactions/" + ReactionFiles[index]) : null;
        }

        public static Texture2D Career(int route)
        {
            return route >= 0 && route < CareerFiles.Length ? Load("Careers/" + CareerFiles[route]) : null;
        }

        public static Rect BoardRect(Vector2 feet, float width)
        {
            float scale = width / 256f;
            return new Rect(feet.x - 128 * scale, feet.y - 352 * scale, width, 384 * scale);
        }

        public static void Draw(Rect rect, Texture texture)
        {
            if (texture != null)
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
        }

        static Texture2D Character(string folder, string suffix, int avatar, int stage)
        {
            if (stage < 1 || stage > 6)
                return null;
            string id = AvatarCatalog.Id(avatar);
            return Load($"{folder}/{id}/{id.ToLowerInvariant()}_s0{stage}_{suffix}");
        }

        static Texture2D Load(string path)
        {
            if (!Textures.TryGetValue(path, out var texture))
            {
                texture = Resources.Load<Texture2D>("Characters/" + path);
                Textures.Add(path, texture);
            }
            return texture;
        }
    }
}
