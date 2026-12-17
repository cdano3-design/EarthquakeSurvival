using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Dynamically applies the player's equipped Unlockable Character / Outfit onto the 3D Player Avatar
    /// (Torso, Shoulders, Sleeves, Pants, First-Person Cover Arms, Safety Helmet, Reflective Vest, Go-Bag)
    /// AND activates that character's DRRM gameplay perk!
    /// </summary>
    public class PlayerOutfitApplier : MonoBehaviour
    {
        private void Start()
        {
            ApplyEquippedOutfit();
        }

        public void ApplyEquippedOutfit()
        {
            CharacterOutfitInfo outfit = ProgressionRewardManager.EquippedOutfit;

            // Preserve the woven shirt & denim fabric textures from the avatar's base materials!
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            Texture shirtTex = null;
            Texture pantsTex = null;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || renderers[i].sharedMaterial == null) continue;
                string rn = renderers[i].gameObject.name;
                if (rn == "Torso" && shirtTex == null)
                    shirtTex = renderers[i].sharedMaterial.HasProperty("_BaseMap") ? renderers[i].sharedMaterial.GetTexture("_BaseMap") : renderers[i].sharedMaterial.mainTexture;
                if (rn == "LegTube" && pantsTex == null)
                    pantsTex = renderers[i].sharedMaterial.HasProperty("_BaseMap") ? renderers[i].sharedMaterial.GetTexture("_BaseMap") : renderers[i].sharedMaterial.mainTexture;
            }

            Material shirtMat = CreateOutfitMat("Outfit_Shirt", outfit.shirtColor, 0.18f, 0f, null, shirtTex);
            Material pantsMat = CreateOutfitMat("Outfit_Pants", outfit.pantsColor, 0.14f, 0f, null, pantsTex);
            Material helmetMat = CreateOutfitMat("Outfit_Helmet", outfit.helmetColor, 0.45f, 0.12f);
            Material vestMat = CreateOutfitMat("Outfit_VestStrip", outfit.vestStripeColor, 0.65f, 0.10f, outfit.vestStripeColor * 0.55f);
            Material bagMat = CreateOutfitMat("Outfit_Bag", outfit.bagColor, 0.25f, 0f);

            // 1. Re-color 3D Avatar + Tailored Shirt Parts + First-Person Cover Shield Arms
            Transform bodyRoot = null;
            Transform headPivot = null;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                string n = r.gameObject.name;

                if (n == "Torso" || n == "ChestContour" || n == "ShirtCollar" || n == "CollarLapelL" || n == "CollarLapelR" ||
                    n == "ChestPocketL" || n == "ChestPocketR" || n == "ShirtHemTrim" ||
                    n == "ShoulderL" || n == "ShoulderR" || n == "UpperArm" ||
                    n == "LeftShieldArm" || n == "RightShieldArm")
                {
                    r.material = shirtMat;
                    if (n == "Torso") bodyRoot = r.transform.parent;
                }
                else if (n == "LegTube" || n == "ShinTube" || n == "KneeJoint" || n == "PelvisContour")
                {
                    r.material = pantsMat;
                }
                else if (n == "BagMain")
                {
                    r.material = bagMat;
                }
                else if (n == "HairCap" || n == "HairFringe" || n == "HairSideL" || n == "HairSideR")
                {
                    if (n == "HairCap") headPivot = r.transform.parent;
                    r.gameObject.SetActive(!outfit.wearsSafetyHelmet);
                }
            }

            // 2. Attach Detailed 3D Safety Helmet (Dome, Crest, Brim, Headlamp & Visor!) if character wears one!
            if (outfit.wearsSafetyHelmet && headPivot != null)
            {
                GameObject hDome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hDome.name = "Outfit_SafetyHelmet";
                hDome.transform.SetParent(headPivot, false);
                hDome.transform.localPosition = new Vector3(0f, 0.145f, 0f);
                hDome.transform.localScale = new Vector3(0.42f, 0.26f, 0.43f);
                hDome.GetComponent<Renderer>().material = helmetMat;
                Destroy(hDome.GetComponent<Collider>());

                GameObject hCrest = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hCrest.name = "Outfit_HelmetCrest";
                hCrest.transform.SetParent(headPivot, false);
                hCrest.transform.localPosition = new Vector3(0f, 0.255f, 0f);
                hCrest.transform.localScale = new Vector3(0.07f, 0.05f, 0.34f);
                hCrest.GetComponent<Renderer>().material = helmetMat;
                Destroy(hCrest.GetComponent<Collider>());

                GameObject hBrim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                hBrim.name = "Outfit_HelmetBrim";
                hBrim.transform.SetParent(headPivot, false);
                hBrim.transform.localPosition = new Vector3(0f, 0.125f, 0.045f);
                hBrim.transform.localScale = new Vector3(0.46f, 0.024f, 0.48f);
                hBrim.GetComponent<Renderer>().material = helmetMat;
                Destroy(hBrim.GetComponent<Collider>());

                Material lampMat = CreateOutfitMat("Outfit_Lamp", new Color(1f, 0.96f, 0.82f), 0.6f, 0f, new Color(1f, 0.92f, 0.65f) * 2.0f);
                GameObject hLamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hLamp.name = "Outfit_Headlamp";
                hLamp.transform.SetParent(headPivot, false);
                hLamp.transform.localPosition = new Vector3(0f, 0.18f, 0.21f);
                hLamp.transform.localScale = new Vector3(0.085f, 0.055f, 0.04f);
                hLamp.GetComponent<Renderer>().material = lampMat;
                Destroy(hLamp.GetComponent<Collider>());
            }

            // 3. Attach High-Vis Cylindrical Reflective Safety Vest Stripes if character wears a responder vest!
            if (outfit.wearsReflectiveVest && bodyRoot != null)
            {
                CreateVestStrip("Outfit_ReflectStrip1", bodyRoot, new Vector3(0f, 1.03f, 0f), vestMat);
                CreateVestStrip("Outfit_ReflectStrip2", bodyRoot, new Vector3(0f, 1.24f, 0f), vestMat);
            }

            // 4. Apply Character Gameplay Perks!
            PlayerController pc = GetComponent<PlayerController>();
            if (pc != null && outfit.sprintBonusMult > 1.001f)
            {
                pc.sprintSpeed *= outfit.sprintBonusMult;
            }

            PlayerCarrySystem carry = GetComponent<PlayerCarrySystem>();
            if (carry != null && outfit.carrySpeedBonus > 0.001f)
            {
                carry.carrySpeedMultiplier = Mathf.Clamp(carry.carrySpeedMultiplier + outfit.carrySpeedBonus, 0.85f, 1.05f);
            }

            PlayerTools tools = GetComponent<PlayerTools>();
            if (tools != null && outfit.extraBandages > 0)
            {
                tools.maxBandages += outfit.extraBandages;
                tools.bandageCharges = tools.maxBandages;
            }
        }

        private void CreateVestStrip(string name, Transform parent, Vector3 localPos, Material mat)
        {
            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            strip.name = name;
            strip.transform.SetParent(parent, false);
            strip.transform.localPosition = localPos;
            strip.transform.localScale = new Vector3(0.515f, 0.030f, 0.320f);
            strip.GetComponent<Renderer>().material = mat;
            Destroy(strip.GetComponent<Collider>());
        }

        private Material CreateOutfitMat(string name, Color color, float smoothness, float metallic, Color? emission = null, Texture baseTex = null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            Material m = new Material(s) { name = name };
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (baseTex != null)
            {
                m.mainTexture = baseTex;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", baseTex);
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (emission.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }
    }
}
