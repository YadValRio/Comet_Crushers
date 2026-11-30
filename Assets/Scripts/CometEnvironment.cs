using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CometEnvironment : MonoBehaviour {
    private Material groundMaterial;
    private Material metalMaterial;
    private Material darkMaterial;
    private Material starMaterial;
    private Material earthMaterial;
    private Material landMaterial;
    private Material blueMaterial;
    private Material orangeMaterial;
    private Material windowMaterial;
    private Material redMaterial;
    private Material craterMaterial;

    //load the environment without changing the existing scene scripts
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize() {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        loadEnvironment();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        loadEnvironment();
    }

    private static void loadEnvironment() {
        if (Object.FindAnyObjectByType<CometEnvironment>() != null) {
            return; //already loaded
        }

        GameObject environment = new GameObject("Comet Environment");
        environment.AddComponent<CometEnvironment>();
    }

    private IEnumerator Start() {
        yield return null; //wait for the turret and camera setup

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) {
            Debug.LogWarning("Environment material shader was not found.");
            yield break;
        }

        groundMaterial = createMaterial(shader, new Color(.42f, .4f, .44f));
        metalMaterial = createMaterial(shader, new Color(.75f, .77f, .8f));
        darkMaterial = createMaterial(shader, new Color(.08f, .12f, .18f));
        starMaterial = createMaterial(shader, new Color(.8f, .85f, 1f));
        earthMaterial = createMaterial(shader, new Color(.1f, .35f, .85f));
        landMaterial = createMaterial(shader, new Color(.2f, .6f, .25f));
        blueMaterial = createMaterial(shader, new Color(.08f, .22f, .6f));
        orangeMaterial = createMaterial(shader, new Color(.95f, .45f, .08f));
        craterMaterial = createMaterial(shader, new Color(.24f, .22f, .28f));
        windowMaterial = createGlowMaterial(shader, new Color(1f, .8f, .3f));
        redMaterial = createGlowMaterial(shader, new Color(1f, .15f, .1f));
        starMaterial.EnableKeyword("_EMISSION");
        starMaterial.SetColor("_EmissionColor", new Color(.8f, .85f, 1f));

        //make the ground a large grey moon surface, keep its existing collision
        GameObject ground = GameObject.Find("Ground");
        if (ground != null) {
            ground.transform.localScale = new Vector3(40, 1, 40);
            Renderer groundRenderer = ground.GetComponent<Renderer>();
            if (groundRenderer != null) {
                groundRenderer.sharedMaterial = groundMaterial;
            }
        }

        //base platform and low buildings behind the turret
        createObject(PrimitiveType.Cylinder, "Base Platform", new Vector3(0, .25f, 0), new Vector3(11, .25f, 11), metalMaterial);
        createObject(PrimitiveType.Cube, "Rear Building", new Vector3(0, .7f, -10), new Vector3(8, 1.4f, 4), metalMaterial);
        createObject(PrimitiveType.Cube, "Building Roof", new Vector3(0, 1.45f, -10), new Vector3(8.4f, .1f, 4.4f), orangeMaterial);
        createObject(PrimitiveType.Cube, "Left Storage", new Vector3(-11, .6f, -6), new Vector3(3, 1.2f, 4), blueMaterial);
        createObject(PrimitiveType.Cube, "Right Storage", new Vector3(11, .6f, -6), new Vector3(3, 1.2f, 4), blueMaterial);

        //lights around the edge of the base platform
        for (int i = 0; i < 12; i++) {
            Vector3 position = circlePosition(i * 30, 5.2f, .55f);
            createObject(PrimitiveType.Sphere, "Base Light " + i, position, Vector3.one * .3f, i % 2 == 0 ? orangeMaterial : windowMaterial);
        }

        //habitat domes
        createDome(new Vector3(0, 0, -18), 8);
        createDome(new Vector3(-16, 0, -10), 6);
        createDome(new Vector3(16, 0, -10), 6);

        //walkway tubes from the rear building to the side domes
        createTube(new Vector3(-4, .6f, -10), new Vector3(-14, .6f, -10));
        createTube(new Vector3(4, .6f, -10), new Vector3(14, .6f, -10));

        //solar panels on posts
        foreach (float x in new[] { -18f, 18f }) {
            foreach (float z in new[] { 5f, 11f }) {
                createObject(PrimitiveType.Cylinder, "Panel Post", new Vector3(x, .75f, z), new Vector3(.3f, .75f, .3f), metalMaterial);
                createObject(PrimitiveType.Cube, "Panel Frame", new Vector3(x, 1.55f, z), new Vector3(3.3f, .1f, 5.3f), metalMaterial);
                createObject(PrimitiveType.Cube, "Solar Panel", new Vector3(x, 1.63f, z), new Vector3(3, .1f, 5), blueMaterial);
            }
        }

        //antenna with a red warning light
        createObject(PrimitiveType.Cylinder, "Antenna Mast", new Vector3(-9, 2, -13), new Vector3(.25f, 2, .25f), metalMaterial);
        createObject(PrimitiveType.Sphere, "Antenna Dish", new Vector3(-9, 4.2f, -13), new Vector3(2, 2, .5f), orangeMaterial);
        createObject(PrimitiveType.Sphere, "Antenna Light", new Vector3(-9, 5.4f, -13), Vector3.one * .4f, redMaterial);

        //fuel tanks
        for (int i = 0; i < 3; i++) {
            float x = 7 + i * 1.8f;
            createObject(PrimitiveType.Capsule, "Fuel Tank " + i, new Vector3(x, 1.2f, -15), new Vector3(1.4f, 1.2f, 1.4f), orangeMaterial);
        }

        //landing pad
        createObject(PrimitiveType.Cylinder, "Landing Pad", new Vector3(20, .05f, 20), new Vector3(10, .05f, 10), orangeMaterial);
        createObject(PrimitiveType.Cylinder, "Pad Center", new Vector3(20, .07f, 20), new Vector3(8, .05f, 8), darkMaterial);
        for (int i = 0; i < 6; i++) {
            Vector3 position = new Vector3(20, .3f, 20) + circlePosition(i * 60, 4.6f, 0);
            createObject(PrimitiveType.Sphere, "Pad Light " + i, position, Vector3.one * .4f, redMaterial);
        }

        System.Random random = new System.Random(4361);

        //craters are a light rim with a darker center, outside the base
        for (int i = 0; i < 20; i++) {
            float distance = random.Next(32, 80);
            float size = random.Next(3, 10);
            createObject(PrimitiveType.Cylinder, "Crater Rim " + i, circlePosition(i * 18, distance, .02f), new Vector3(size, .01f, size), metalMaterial);
            createObject(PrimitiveType.Cylinder, "Crater " + i, circlePosition(i * 18, distance, .04f), new Vector3(size * .8f, .01f, size * .8f), craterMaterial);
        }

        //stars all around the play area
        for (int i = 0; i < 150; i++) {
            float angle = random.Next(0, 360) * Mathf.Deg2Rad;
            Vector3 position = new Vector3(Mathf.Sin(angle) * 150, random.Next(10, 120), Mathf.Cos(angle) * 150);
            createObject(PrimitiveType.Sphere, "Star " + i, position, Vector3.one * .35f, starMaterial);
        }

        //earth in the distance
        Vector3 earth = new Vector3(-50, 50, 120);
        createObject(PrimitiveType.Sphere, "Earth", earth, Vector3.one * 18, earthMaterial);
        //continents poke slightly out of the side facing the base
        createObject(PrimitiveType.Sphere, "Land 1", earth + new Vector3(0, 2, -5), new Vector3(8, 7, 9), landMaterial);
        createObject(PrimitiveType.Sphere, "Land 2", earth + new Vector3(5, -3, -4), new Vector3(7, 5, 8), landMaterial);

        Camera camera = Camera.main;
        if (camera != null) {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.01f, .02f, .045f);
            camera.farClipPlane = Mathf.Max(camera.farClipPlane, 250f);
        }

        //use the scene's light if it already has one
        Light sceneLight = Object.FindAnyObjectByType<Light>();
        if (sceneLight == null) {
            GameObject lightObject = new GameObject("Environment Light");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.rotation = Quaternion.Euler(40, -30, 0);
            sceneLight = lightObject.AddComponent<Light>();
            sceneLight.type = LightType.Directional;
        }
        sceneLight.color = new Color(.75f, .85f, 1f);
        sceneLight.intensity = 1f;
    }

    private Material createMaterial(Shader shader, Color color) {
        Material material = new Material(shader);
        material.SetColor("_BaseColor", color);
        return material;
    }

    private Material createGlowMaterial(Shader shader, Color color) {
        Material material = createMaterial(shader, color);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color);
        return material;
    }

    //point on a circle around the turret, angle in degrees
    private Vector3 circlePosition(float angle, float distance, float height) {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(radians) * distance, height, Mathf.Cos(radians) * distance);
    }

    //the bottom half of the sphere is hidden under the ground
    private void createDome(Vector3 position, float width) {
        createObject(PrimitiveType.Sphere, "Dome", position, new Vector3(width, width * .9f, width), metalMaterial);
        createObject(PrimitiveType.Cylinder, "Dome Band", position + Vector3.up * .3f, new Vector3(width * 1.05f, .3f, width * 1.05f), blueMaterial);
        for (int i = 0; i < 8; i++) {
            Vector3 window = position + circlePosition(i * 45, width * .47f, 1.2f);
            createObject(PrimitiveType.Sphere, "Dome Window", window, Vector3.one * .55f, windowMaterial);
        }
    }

    private void createTube(Vector3 start, Vector3 end) {
        float length = Vector3.Distance(start, end);
        Vector3 center = (start + end) * .5f;
        createObject(PrimitiveType.Cube, "Walkway", center, new Vector3(length, .9f, .9f), metalMaterial);
        createObject(PrimitiveType.Cube, "Walkway Stripe", center, new Vector3(length, .15f, .95f), orangeMaterial);
    }

    private void createObject(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material) {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(transform, false);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;

        Collider collider = obj.GetComponent<Collider>();
        if (collider != null) {
            collider.enabled = false; //decorations should not block projectiles
            Destroy(collider);
        }
    }

    private void OnDestroy() {
        Destroy(groundMaterial);
        Destroy(metalMaterial);
        Destroy(darkMaterial);
        Destroy(starMaterial);
        Destroy(earthMaterial);
        Destroy(landMaterial);
        Destroy(blueMaterial);
        Destroy(orangeMaterial);
        Destroy(windowMaterial);
        Destroy(redMaterial);
        Destroy(craterMaterial);
    }
}
