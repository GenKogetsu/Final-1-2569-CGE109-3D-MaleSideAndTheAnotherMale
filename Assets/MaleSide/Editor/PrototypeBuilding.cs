using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace MaleSide.Editor
{
    public static partial class PrototypeBuilder
    {
        static void BuildFloors()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.37f, .43f, .47f);
            var fill = Group("Building Fill", level).AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(51, -22, 0);
            fill.color = new Color(.63f, .76f, .88f);
            fill.intensity = .38f;
            var nine = Group("Floor 09", level).transform;
            Box("Slab", nine, P(0, -.15f, 0), P(24, .3f, 20), floor);
            Shell(nine, 0);
            Wall(nine, 0, -7, -10, -7, -3);
            Wall(nine, 0, -7, -1.4f, -7, 4.5f);
            Wall(nine, 0, -12, 2.3f, -10.5f, 2.3f);
            Wall(nine, 0, -7, 3.8f, -5, 3.8f);
            Wall(nine, 0, -3.1f, 3.8f, 4.4f, 3.8f);
            Wall(nine, 0, 4.4f, 3.8f, 4.4f, 10);
            Wall(nine, 0, -4, -3.5f, 2.8f, -3.5f);
            Wall(nine, 0, -4, -3.5f, -4, .65f);
            Wall(nine, 0, 2.8f, -.5f, 2.8f, 3.8f);
            Wall(nine, 0, 7.5f, -10, 7.5f, -3.8f);
            Wall(nine, 0, 7.5f, -2.2f, 7.5f, 2.8f);
            Wall(nine, 0, 8, 3.8f, 12, 3.8f);
            Wall(nine, 0, 7.5f, 7, 7.5f, 10);

            Desk(nine, -1, 0, -2, 2.8f);
            Desk(nine, -1, 0, -.6f, 2.8f);
            Desk(nine, -1, 0, .8f, 2.8f);
            Desk(nine, 2.5f, 0, -6);
            Desk(nine, -5.4f, 0, 6.7f);
            for (int i = 0; i < 4; i++)
            {
                CeilingLamp(nine, -9, 0, -7 + i * 4.5f);
                CeilingLamp(nine, 5.7f, 0, -7 + i * 4.5f);
            }
            CeilingLamp(nine, -1, 0, -1);
            CeilingLamp(nine, -1, 0, 5.5f);
            Sign(nine, "09  /  STAIRS", P(-7.03f, 2.15f, -3.8f), -90);

            var stairs = Group("Stairs 09 to 10", level).transform;
            for (int i = 0; i < 20; i++)
            {
                var height = (i + 1) * .20f;
                Box($"Tread {i + 1:00}", stairs, P(-9, height - .10f, -4.8f + i * .41f),
                    P(2.35f, .20f, .43f), metal);
            }
            for (int i = 0; i < 7; i++)
            {
                var z = -4.8f + i * 1.23f;
                Box("Handrail Post", stairs, P(-10.12f, .62f + i * .6f, z), P(.07f, 1.07f, .07f), teal);
            }
            var rail = Box("Handrail", stairs, P(-10.12f, 2.94f, -.9f), P(.08f, .08f, 8.8f), teal);
            rail.transform.rotation = Quaternion.Euler(-26, 0, 0);

            var ten = Group("Floor 10", level).transform;
            Box("Main Slab", ten, P(1.55f, 3.85f, 0), P(20.9f, .30f, 20), floor);
            Box("Stair West Slab", ten, P(-11.15f, 3.85f, 0), P(1.7f, .30f, 20), floor);
            Box("Upper Landing", ten, P(-8.7f, 3.85f, 6.55f), P(3.2f, .3f, 6.9f), floor);
            Box("South Landing", ten, P(-8.7f, 3.85f, -7.5f), P(3.2f, .3f, 5), floor);
            Shell(ten, 4);
            Box("Roof", ten, P(0, 7.12f, 0), P(24, .24f, 20), floor);
            Wall(ten, 4, -7.1f, -9.9f, -7.1f, 2.7f);
            Wall(ten, 4, -3.4f, -.6f, -3.4f, 2.1f);
            Wall(ten, 4, -3.4f, 4.75f, -3.4f, 9.9f);
            Wall(ten, 4, -.9f, 6.8f, -.9f, 9.9f);
            Wall(ten, 4, -1.9f, -.9f, 2.7f, -.9f);
            Wall(ten, 4, 4, -7.1f, 4, -1);
            Wall(ten, 4, 4, -7.1f, 10.9f, -7.1f);
            Wall(ten, 4, 4, -1, 6.2f, -1);
            Wall(ten, 4, 7.8f, -1, 10.9f, -1);
            Wall(ten, 4, 10.9f, -1, 10.9f, -3.25f);
            Wall(ten, 4, 10.9f, -4.75f, 10.9f, -7);
            DoorFrame(ten, P(7, 4, -1), 0);
            DoorFrame(ten, P(10.9f, 4, -4), 90);
            Sign(ten, "OFFICE  /  ENTRY", P(7, 6.45f, -.88f), 180);
            Sign(ten, "SERVICE", P(10.75f, 6.45f, -4), 90);
            Sign(ten, "10  /  STAFF ONLY", P(-6.8f, 6.15f, 7.5f), 180);
            Sign(ten, "09", P(3, 6.12f, 6.7f), 180);
            Desk(ten, 7, 4, -4.37f);
            Desk(ten, -1.55f, 4, 7.9f);
            Desk(ten, 1, 4, -5.1f);
            Box("Monitor", ten, P(7.55f, 5.12f, -4.61f), P(.65f, .36f, .09f), ink);
            Box("Monitor glow", ten, P(7.55f, 5.12f, -4.66f), P(.58f, .28f, .012f), teal);
            Box("Desk Side Cabinet", ten, P(8.13f, 4.36f, -4.42f), P(.37f, .72f, .75f), metal);
            BuildDucts(ten);
            Box("Reception Cabinet", ten, P(4.43f, 4.62f, -2.25f), P(.70f, 1.24f, .95f), metal);
            Box("File Drawer Upper", ten, P(4.78f, 4.86f, -2.25f), P(.03f, .40f, .82f), ink);
            Box("File Drawer Lower", ten, P(4.78f, 4.35f, -2.25f), P(.03f, .40f, .82f), ink);
            Box("Office Notice Board", ten, P(5.20f, 5.72f, -1.12f), P(1.23f, .76f, .065f), ink);
            Box("Office Schedule", ten, P(5.20f, 5.73f, -1.16f), P(.86f, .54f, .012f), wall);
            Sign(ten, "FRONT", P(7, 6.36f, -1.16f), 0);
            Sign(ten, "SERVICE", P(10.71f, 6.36f, -4), 90);
            CeilingLamp(ten, 7, 4, -3.4f, true);
            CeilingLamp(ten, -8.6f, 4, 5.65f);
            CeilingLamp(ten, -4.5f, 4, 4.9f);
            CeilingLamp(ten, -.5f, 4, 3.5f);
            CeilingLamp(ten, 3.2f, 4, 5.5f);
            CeilingLamp(ten, 7, 4, 1.1f);
            CeilingLamp(ten, 11.38f, 4, -3.7f);
            CeilingLamp(ten, .5f, 4, -4);
        }

        static void BuildDucts(Transform floor10)
        {
            var ductwork = Group("Vent Ductwork", floor10).transform;
            Duct("A", 11.20f, -2.85f, .56f, amber);
            Duct("B", 11.69f, -5.70f, .43f, teal);

            void Duct(string name, float x, float outlet, float width, Material marker)
            {
                const float start = 1.95f;
                float length = start - outlet;
                float center = (start + outlet) * .5f;
                var root = Group("Duct " + name, ductwork).transform;
                Box("Top", root, P(x, 6.78f, center), P(width, .10f, length), metal);
                Box("Floor Pan", root, P(x, 5.84f, center + .15f), P(width, .08f, length - .30f), metal);
                Box("Outer Wall", root, P(x + width / 2, 6.32f, center), P(.06f, .99f, length), metal);
                Box("Inner Wall", root, P(x - width / 2, 6.50f, center), P(.055f, .63f, length), metal);
                Box("Outlet Marker", root, P(x, 6.32f, outlet - .04f), P(width, .12f, .08f), marker);
                for (int i = 0; i < 3; i++)
                    Box("Grille Slat", root, P(x, 6.03f + i * .20f, outlet), P(width, .028f, .06f), ink);
            }
        }

        static void Shell(Transform parent, float y)
        {
            Wall(parent, y, -12, -10, 12, -10);
            Wall(parent, y, -12, 10, 12, 10);
            Wall(parent, y, -12, -10, -12, 10);
            Wall(parent, y, 12, -10, 12, 10);
        }

        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.position = position;
            obj.transform.localScale = scale;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            return obj;
        }

        static void Wall(Transform parent, float y, float x1, float z1, float x2, float z2)
        {
            var a = P(x1, y + 1.52f, z1);
            var b = P(x2, y + 1.52f, z2);
            var panel = Box("Wall", parent, (a + b) * .5f, P(.18f, 3.04f, Vector3.Distance(a, b) + .12f), wall);
            panel.transform.rotation = Quaternion.LookRotation(b - a);
            var skirt = Box("Baseboard", parent, (a + b) * .5f - P(0, 1.43f, 0),
                P(.20f, .16f, Vector3.Distance(a, b) + .10f), metal);
            skirt.transform.rotation = panel.transform.rotation;
        }

        static void Desk(Transform parent, float x, float y, float z, float width = 2)
        {
            Box("Desk Top", parent, P(x, y + .82f, z), P(width, .11f, .89f), wood);
            Box("Desk Leg", parent, P(x - width / 2 + .10f, y + .39f, z), P(.12f, .78f, .69f), ink);
            Box("Desk Leg", parent, P(x + width / 2 - .10f, y + .39f, z), P(.12f, .78f, .69f), ink);
        }

        static void CeilingLamp(Transform parent, float x, float y, float z, bool warm = false)
        {
            Box("Ceiling Housing", parent, P(x, y + 2.94f, z), P(.45f, .10f, 1.28f), ink);
            Box("Illuminated Strip", parent, P(x, y + 2.88f, z), P(.31f, .04f, 1.15f), warm ? amber : teal);
            var light = Mark("Practical Light", parent, P(x, y + 2.74f, z)).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 6;
            light.intensity = warm ? 3.4f : 2.45f;
            light.color = warm ? new Color(1, .78f, .58f) : new Color(.69f, .88f, .97f);
        }

        static void DoorFrame(Transform parent, Vector3 pos, float yaw)
        {
            var frame = Mark("Door Frame", parent, pos);
            Box("Jamb", frame, pos + P(-.78f, 1.06f, 0), P(.12f, 2.12f, .27f), ink);
            Box("Jamb", frame, pos + P(.78f, 1.06f, 0), P(.12f, 2.12f, .27f), ink);
            Box("Header", frame, pos + P(0, 2.54f, 0), P(1.67f, .96f, .24f), metal);
            frame.rotation = Quaternion.Euler(0, yaw, 0);
        }

        static void Sign(Transform parent, string content, Vector3 position, float yaw)
        {
            var sign = Mark(content, parent, position);
            sign.rotation = Quaternion.Euler(0, yaw, 0);
            var label = sign.gameObject.AddComponent<TextMeshPro>();
            label.font = FontAsset();
            label.text = content;
            label.fontSize = 2.25f;
            label.color = new Color(.76f, .99f, .91f);
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(3, .4f);
        }
    }
}
