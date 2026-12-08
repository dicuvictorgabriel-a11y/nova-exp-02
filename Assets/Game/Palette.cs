using UnityEngine;

namespace Game
{
    /// <summary>Flat, hand-picked colors shared by the concrete playground and its props.</summary>
    public static class Palette
    {
        static Material concrete, paving, grass, metal, darkMetal, orange, warmLight, soil, football;

        public static Material Concrete => concrete ??= Flat("Concrete", new Color(0.58f, 0.56f, 0.52f), 0.12f);
        public static Material ConcreteLight => Concrete;
        public static Material Paving => paving ??= Flat("Paving", new Color(0.46f, 0.46f, 0.43f), 0.18f);
        public static Material Grass => grass ??= Flat("Grass", new Color(0.33f, 0.42f, 0.24f), 0.08f);
        public static Material Metal => metal ??= Flat("Metal", new Color(0.24f, 0.27f, 0.29f), 0.52f, 0.45f);
        public static Material Soil => soil ??= Flat("Soil", new Color(0.23f, 0.18f, 0.13f), 0.05f);
        public static Material Football => football ??= Flat("Football", new Color(0.78f, 0.77f, 0.72f), 0.22f);

        public static Material DarkMetal => darkMetal ??= Flat("DarkMetal", new Color(0.075f, 0.085f, 0.09f), 0.48f, 0.65f);
        public static Material Orange => orange ??= Flat("SafetyOrange", new Color(0.92f, 0.34f, 0.10f), 0.30f);
        public static Material WarmLight => warmLight ??= Emissive("WarmLight", new Color(1f, 0.72f, 0.38f), 1.8f);

        static Material Base(Color tint, float smoothness, float metallic)
        {
            var shader = Shader.Find("Standard");
            var m = new Material(shader) { color = tint };
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        static Material Flat(string name, Color color, float smoothness, float metallic = 0f)
        {
            var m = Base(color, smoothness, metallic);
            m.name = name;
            return m;
        }

        static Material Emissive(string name, Color color, float intensity)
        {
            var m = Base(color, 0.5f, 0f);
            m.name = name;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }
    }
}
