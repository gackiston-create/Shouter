using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Shouter.Gameplay
{
    // Runtime-authored outdoor district: the playable footprint is exactly 1 km².
    // Close-range geometry is concentrated around the combat district; distant ground
    // and treelines remain inexpensive so mobile devices do not render a thousand props.
    public static class OutdoorWorldBuilder
    {
        private static Material asphalt, concrete, facadeA, facadeB, darkMetal, glass, bark, leafA, leafB, grass, soil, roadPaint;

        public static void Build()
        {
            CreateMaterials();
            ConfigureLighting();
            CreateGroundAndRoad();
            CreateUrbanDistrict();
            CreateForestBelts();
            CreateStreetTrees();
            CreateStreetDetails();
        }

        private static Material Mat(string name, Color color, float metallic = 0f, float smoothness = 0.25f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name, color = color };
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            ApplyProceduralPbr(m, name, metallic, smoothness);
            return m;
        }

        private static void ApplyProceduralPbr(Material material, string surfaceName, float metallic, float smoothness)
        {
            const int size = 512;
            int seed = 23;
            for (int i = 0; i < surfaceName.Length; i++)
                seed = unchecked(seed * 31 + surfaceName[i]);

            var albedoPixels = new Color[size * size];
            var normalPixels = new Color[size * size];
            var packedPixels = new Color[size * size];
            var heights = new float[size * size];

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + seed * 0.017f) / size;
                float v = (y + seed * 0.031f) / size;
                float broad = Mathf.PerlinNoise(u * 5.5f, v * 5.5f);
                float mid = Mathf.PerlinNoise(u * 21f + 13.7f, v * 21f + 8.3f);
                float fine = Mathf.PerlinNoise(u * 83f + 2.1f, v * 83f + 19.4f);
                float height = broad * 0.55f + mid * 0.32f + fine * 0.13f;
                heights[y * size + x] = height;

                float variation = 0.72f + broad * 0.18f + mid * 0.075f + fine * 0.045f;
                albedoPixels[y * size + x] = new Color(variation, variation, variation, 1f);
                float ao = Mathf.Clamp01(0.78f + broad * 0.17f - mid * 0.055f);
                float roughVariation = Mathf.Clamp01(smoothness * (0.72f + mid * 0.56f));
                packedPixels[y * size + x] = new Color(
                    metallic, ao, 0f, roughVariation);
            }

            // Convert the shared height field into a tangent-space normal map.
            const float normalStrength = 3.8f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int left = y * size + (x + size - 1) % size;
                int right = y * size + (x + 1) % size;
                int down = ((y + size - 1) % size) * size + x;
                int up = ((y + 1) % size) * size + x;
                float dx = (heights[right] - heights[left]) * normalStrength;
                float dy = (heights[up] - heights[down]) * normalStrength;
                Vector3 normal = new Vector3(-dx, -dy, 1f).normalized;
                normalPixels[y * size + x] = new Color(
                    normal.x * 0.5f + 0.5f,
                    normal.y * 0.5f + 0.5f,
                    normal.z * 0.5f + 0.5f, 1f);
            }

            var albedo = new Texture2D(size, size, TextureFormat.RGB24, true, false)
            {
                name = surfaceName + " PBR Albedo",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 4
            };
            albedo.SetPixels(albedoPixels);
            albedo.Apply(true, false);

            var normalMap = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = surfaceName + " PBR Normal",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 4
            };
            normalMap.SetPixels(normalPixels);
            normalMap.Apply(true, false);

            var mask = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = surfaceName + " PBR Metallic AO Smoothness",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 4
            };
            mask.SetPixels(packedPixels);
            mask.Apply(true, false);

            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normalMap);
            material.SetFloat("_BumpScale", 0.28f);
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetTexture("_OcclusionMap", mask);
            material.SetFloat("_OcclusionStrength", 0.55f);
            material.SetFloat("_GlossMapScale", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
            material.SetTextureScale("_BumpMap", new Vector2(4f, 4f));
            material.SetTextureScale("_MetallicGlossMap", new Vector2(4f, 4f));
            Debug.Log("SHOUTER_PBR_SURFACE_READY name=" + surfaceName + " resolution=512 maps=albedo,normal,metallic-ao-smoothness");
        }

        private static void CreateMaterials()
        {
            asphalt = Mat("Weathered asphalt", new Color(.105f,.112f,.105f), .04f, .22f);
            concrete = Mat("Aged concrete", new Color(.36f,.35f,.31f), .02f, .18f);
            facadeA = Mat("Aged limestone facade", new Color(.43f,.40f,.34f), .02f, .24f);
            facadeB = Mat("Weathered brick facade", new Color(.31f,.235f,.19f), .02f, .28f);
            darkMetal = Mat("Oxidized street metal", new Color(.095f,.105f,.10f), .68f, .48f);
            glass = Mat("Smoked building glass", new Color(.075f,.105f,.12f), .48f, .78f);
            bark = Mat("Tree bark", new Color(.16f,.105f,.065f), .02f, .2f);
            leafA = Mat("Forest canopy deep green", new Color(.075f,.145f,.075f), .0f, .18f);
            leafB = Mat("Forest canopy olive", new Color(.13f,.19f,.085f), .0f, .16f);
            grass = Mat("Wild grass", new Color(.16f,.20f,.09f), .0f, .12f);
            soil = Mat("Forest soil", new Color(.17f,.145f,.105f), .0f, .12f);
            roadPaint = Mat("Faded road paint", new Color(.49f,.45f,.34f), .0f, .16f);
        }

        private static void ConfigureLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.39f,.43f,.44f);
            RenderSettings.ambientEquatorColor = new Color(.23f,.25f,.22f);
            RenderSettings.ambientGroundColor = new Color(.095f,.09f,.07f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.36f,.37f,.34f);
            RenderSettings.fogDensity = .012f;
            RenderSettings.reflectionIntensity = .55f;

            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader)
            {
                var sky = new Material(skyShader) { name = "Shouter overcast urban sky" };
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", .025f);
                if (sky.HasProperty("_SunSizeConvergence")) sky.SetFloat("_SunSizeConvergence", 4f);
                if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 1.35f);
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(.56f, .61f, .62f));
                if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(.28f, .27f, .24f));
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", 1.05f);
                RenderSettings.skybox = sky;
            }

            var sunObject = new GameObject("Overcast late-afternoon sun");
            sunObject.transform.rotation = Quaternion.Euler(34f, -32f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f,.91f,.78f);
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .78f;
            sun.shadowBias = .045f;
        }

        private static void CreateGroundAndRoad()
        {
            // Unity Plane is 10 x 10 units; scale 100 gives the required 1000 x 1000 m map.
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "WORLD TERRAIN - 1000m x 1000m";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(100f,1f,100f);
            ground.GetComponent<Renderer>().sharedMaterial = soil;

            Box("Main asphalt avenue", new Vector3(0f,.018f,0f), new Vector3(18f,.035f,1000f), asphalt);
            Box("West sidewalk", new Vector3(-10.2f,.055f,0f), new Vector3(2.4f,.12f,1000f), concrete);
            Box("East sidewalk", new Vector3(10.2f,.055f,0f), new Vector3(2.4f,.12f,1000f), concrete);
            Box("Faded center line", new Vector3(0f,.04f,0f), new Vector3(.12f,.012f,1000f), roadPaint);

            // Broken lane markings and patched asphalt establish real road scale.
            for (int z=-480; z<500; z+=22)
            {
                Box("Worn dashed lane marking", new Vector3(4.4f,.042f,z), new Vector3(.10f,.012f,8f), roadPaint);
                Box("Asphalt repair patch", new Vector3(((z/22)%2==0)?-5.8f:6.4f,.039f,z+7), new Vector3(2.1f,.008f,3.8f), soil);
            }
        }

        private static void CreateUrbanDistrict()
        {
            // Six low-rise blocks on either side of the central avenue, with irregular
            // setbacks and heights instead of a repeated sci-fi corridor.
            for (int side=-1; side<=1; side+=2)
            for (int i=0;i<6;i++)
            {
                float z=-90f+i*36f;
                float x=side*(27f+(i%3)*5f);
                float width=18f+(i%2)*5f;
                float height=9f+(i%4)*2.1f;
                Material facade=(i%2==0)?facadeA:facadeB;
                Box("Urban apartment block",new Vector3(x,height*.5f,z),new Vector3(width,height,22f),facade);
                Box("Building roof parapet",new Vector3(x,height+.25f,z),new Vector3(width+.3f,.5f,22.3f),concrete);
                float frontZ=z-(11.15f);
                for(int floor=0;floor<Mathf.Min(3,Mathf.FloorToInt(height/3.0f));floor++)
                for(int col=0;col<3;col++)
                {
                    float wz=z-7.2f+col*7.2f;
                    float wy=1.75f+floor*2.75f;
                    float faceX=x-side*(width*.5f+.035f);
                    Box("Recessed apartment window",new Vector3(faceX,wy,wz),new Vector3(.07f,1.45f,2.25f),glass);
                    Box("Window sill",new Vector3(faceX-side*.07f,wy-.78f,wz),new Vector3(.16f,.12f,2.42f),concrete);
                    Box("Window lintel",new Vector3(faceX-side*.07f,wy+.78f,wz),new Vector3(.16f,.10f,2.42f),concrete);
                }
                // Street-facing balconies, drain pipes and shopfronts.
                float streetFaceX=x-side*(width*.5f+.15f);
                if(i%2==0)
                {
                    Box("Concrete balcony slab",new Vector3(streetFaceX-side*.42f,3.0f,z),new Vector3(.95f,.16f,4.5f),concrete);
                    Box("Balcony railing",new Vector3(streetFaceX-side*.88f,3.55f,z),new Vector3(.07f,1.0f,4.4f),darkMetal);
                }
                Box("Facade drain pipe",new Vector3(x+side*width*.43f,height*.48f,z-10.7f),new Vector3(.12f,height*.9f,.12f),darkMetal);
                Box("Street-level shopfront",new Vector3(streetFaceX,1.45f,z),new Vector3(.14f,2.5f,width*.65f),glass);
                Box("Entrance canopy",new Vector3(streetFaceX-side*.65f,2.85f,z),new Vector3(1.2f,.18f,width*.7f),darkMetal);
            }
        }

        private static void CreateForestBelts()
        {
            // The map stays 1 km square. Dense woodland pockets frame the urban district,
            // with a readable green transition rather than a hard biome boundary.
            var rng = new System.Random(271828);
            for(int i=0;i<92;i++)
            {
                float x, z;
                if(i<48) { x=-115f-(float)rng.NextDouble()*330f; z=-460f+(float)rng.NextDouble()*920f; }
                else { x=115f+(float)rng.NextDouble()*330f; z=-460f+(float)rng.NextDouble()*920f; }
                float scale=.78f+(float)rng.NextDouble()*.72f;
                Tree(x,z,scale,(i%3==0)?leafB:leafA);
            }

            // Understory is concentrated in the forest edge, not spread across the road.
            for(int i=0;i<84;i++)
            {
                float x=(i%2==0?-1f:1f)*(115f+(float)rng.NextDouble()*125f);
                float z=-440f+(float)rng.NextDouble()*880f;
                float s=.45f+(float)rng.NextDouble()*.75f;
                var shrub=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                shrub.name="Wild shrub";
                shrub.transform.position=new Vector3(x,.48f*s,z);
                shrub.transform.localScale=new Vector3(1.35f*s,.95f*s,1.2f*s);
                shrub.GetComponent<Renderer>().sharedMaterial=(i%3==0)?leafB:grass;
                Object.DestroyImmediate(shrub.GetComponent<Collider>());
            }

            // Small grass clusters and exposed rocks near the roadside.
            for(int i=0;i<70;i++)
            {
                float x=(i%2==0?-1f:1f)*(12f+(float)rng.NextDouble()*26f);
                float z=-115f+(float)rng.NextDouble()*230f;
                var tuft=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                tuft.name="Roadside grass clump";
                tuft.transform.position=new Vector3(x,.28f,z);
                tuft.transform.localScale=new Vector3(.10f,.42f,.10f);
                tuft.transform.rotation=Quaternion.Euler(0f,(float)rng.NextDouble()*360f,(float)rng.NextDouble()*22f);
                tuft.GetComponent<Renderer>().sharedMaterial=grass;
                Object.DestroyImmediate(tuft.GetComponent<Collider>());
            }
        }

        private static void Tree(float x,float z,float scale,Material canopy)
        {
            var trunk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name="Tree trunk";
            trunk.transform.position=new Vector3(x,2.1f*scale,z);
            trunk.transform.localScale=new Vector3(.30f*scale,2.1f*scale,.30f*scale);
            trunk.GetComponent<Renderer>().sharedMaterial=bark;
            Object.DestroyImmediate(trunk.GetComponent<Collider>());

            var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name="Irregular tree canopy";
            crown.transform.position=new Vector3(x,.25f+4.0f*scale,z);
            crown.transform.localScale=new Vector3(3.1f*scale,2.8f*scale,3.0f*scale);
            crown.GetComponent<Renderer>().sharedMaterial=canopy;
            Object.DestroyImmediate(crown.GetComponent<Collider>());

            var crown2=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown2.name="Tree canopy cluster";
            crown2.transform.position=new Vector3(x+1.15f*scale,4.0f*scale,z-.35f*scale);
            crown2.transform.localScale=new Vector3(2.0f*scale,2.1f*scale,2.2f*scale);
            crown2.GetComponent<Renderer>().sharedMaterial=(canopy==leafA)?leafB:leafA;
            Object.DestroyImmediate(crown2.GetComponent<Collider>());
        }

        private static void CreateStreetTrees()
        {
            // Trees sit between the sidewalks and the first apartment row so the
            // street reads as an urban/woodland edge from the bodycam viewpoint.
            for (int i = 0; i < 14; i++)
            {
                float z = -155f + i * 24f;
                float scale = .68f + (i % 3) * .11f;
                Tree(-15.8f, z, scale, (i % 2 == 0) ? leafA : leafB);
                Tree(15.8f, z + 10f, scale * .92f, (i % 2 == 0) ? leafB : leafA);
            }
        }

        private static void CreateStreetDetails()
        {
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<12;i++)
            {
                float z=-105f+i*19f;
                float x=side*12.1f;
                Box("Street curb",new Vector3(x,.16f,z),new Vector3(.22f,.28f,13f),concrete);
                if(i%2==0)
                {
                    var pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pole.name="Weathered streetlight pole";
                    pole.transform.position=new Vector3(side*13.4f,4.0f,z);
                    pole.transform.localScale=new Vector3(.075f,4f,.075f);
                    pole.GetComponent<Renderer>().sharedMaterial=darkMetal;
                    Object.DestroyImmediate(pole.GetComponent<Collider>());
                    Box("Streetlight arm",new Vector3(side*12.8f,7.8f,z),new Vector3(.95f,.08f,.08f),darkMetal);
                    var head=Box("Streetlight housing",new Vector3(side*12.35f,7.72f,z),new Vector3(.48f,.12f,.25f),darkMetal);
                    var lightObject=new GameObject("Warm streetlight");
                    lightObject.transform.position=new Vector3(side*12.2f,7.45f,z);
                    var light=lightObject.AddComponent<Light>();
                    light.type=LightType.Point; light.color=new Color(1f,.78f,.52f);
                    light.intensity=4.5f; light.range=10f; light.shadows=LightShadows.None;
                }
            }

            // Roadside rubble, discarded timber and stones add irregularity to the foreground.
            var random=new System.Random(1414);
            for(int i=0;i<34;i++)
            {
                float side=i%2==0?-1f:1f;
                float x=side*(10.8f+(float)random.NextDouble()*5.5f);
                float z=-95f+(float)random.NextDouble()*190f;
                var rock=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name="Roadside rubble";
                rock.transform.position=new Vector3(x,.18f,z);
                rock.transform.localScale=new Vector3(.25f+(float)random.NextDouble()*.55f,.15f,.22f+(float)random.NextDouble()*.4f);
                rock.GetComponent<Renderer>().sharedMaterial=concrete;
                Object.DestroyImmediate(rock.GetComponent<Collider>());
            }
        }

        private static GameObject Box(string name,Vector3 position,Vector3 scale,Material material)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name=name; o.transform.position=position; o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=material;
            return o;
        }
    }
}