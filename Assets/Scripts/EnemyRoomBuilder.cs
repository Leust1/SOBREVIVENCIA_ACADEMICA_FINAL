using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Editor script para criar a sala do inimigo (Sala 2)
/// Run via: Tools → Build Enemy Room
/// </summary>
public class EnemyRoomBuilder : MonoBehaviour
{
#if UNITY_EDITOR
    [MenuItem("Tools/Build Enemy Room (Sala 2)")]
    public static void BuildEnemyRoom()
    {
        var parent = new GameObject("Sala_Inimigo");
        parent.transform.position = new Vector3(10, 0, 30);
        Undo.RegisterCreatedObjectUndo(parent, "Create Enemy Room");

        System.Action<Vector3, Vector3, string, Color> CreateWall = (pos, scale, name, color) =>
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.transform.SetParent(parent.transform);
            Undo.RegisterCreatedObjectUndo(go, "Create Wall");
            
            var r = go.GetComponent<Renderer>();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            r.material = mat;
        };

        System.Action<Vector3, string, float> CreateEnemy = (pos, name, health) =>
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.2f, 1.8f, 1.2f);
            go.transform.SetParent(parent.transform);
            Undo.RegisterCreatedObjectUndo(go, "Create Enemy");
            
            var r = go.GetComponent<Renderer>();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = new Color(0.6f, 0.1f, 0.1f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.8f, 0f, 0f) * 1.5f);
            r.material = mat;
            
            var cc = go.GetComponent<CapsuleCollider>();
            cc.height = 1.8f;
            cc.radius = 0.5f;
            cc.center = new Vector3(0, 0.9f, 0);
            
            var agent = go.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.speed = 3.5f;
            agent.stoppingDistance = 1.8f;
            agent.acceleration = 8f;
            agent.angularSpeed = 120f;
            
            var enemy = go.AddComponent<Enemy>();
            enemy.maxHealth = health;
            enemy.damage = 25f;
            enemy.detectionRange = 20f;
            enemy.attackRange = 2.2f;
            enemy.giveUpRange = 30f;
            enemy.chaseSpeed = 3.5f;
            
            var audio = go.AddComponent<AudioSource>();
            audio.spatialBlend = 1f;
            audio.volume = 0.8f;
            
            go.tag = "Enemy";
        };

        // === PAREDES ===
        CreateWall(new Vector3(3, 1.5f, 30), new Vector3(1, 3, 14), "Parede_S2_Oeste_Nova", new Color(0.3f, 0.2f, 0.15f));
        CreateWall(new Vector3(10, 1.5f, 30), new Vector3(8, 3, 1), "Arena_Centro_H", new Color(0.25f, 0.15f, 0.1f));
        CreateWall(new Vector3(6, 1.5f, 27), new Vector3(1, 3, 6), "Arena_Esq_V", new Color(0.25f, 0.15f, 0.1f));
        CreateWall(new Vector3(14, 1.5f, 33), new Vector3(1, 3, 6), "Arena_Dir_V", new Color(0.25f, 0.15f, 0.1f));

        // === INIMIGOS ===
        CreateEnemy(new Vector3(10, 1.5f, 30), "Inimigo_Boss", 300f);
        CreateEnemy(new Vector3(6, 1.5f, 27), "Inimigo_Menor_1", 100f);
        CreateEnemy(new Vector3(14, 1.5f, 33), "Inimigo_Menor_2", 100f);

        // === KITS MÉDICOS ===
        CreateHealthPickup(new Vector3(3, 1f, 25), "Kit_Medico_1");
        CreateHealthPickup(new Vector3(17, 1f, 35), "Kit_Medico_2");

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("✅ Sala do Inimigo criada!");
    }

    private static void CreateHealthPickup(Vector3 pos, string name)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
        var r = go.GetComponent<Renderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = Color.green;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.green * 2f);
        r.material = mat;
        
        var sc = go.GetComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 0.6f;
        
        var pickup = go.AddComponent<HealthPickup>();
        pickup.healAmount = 30f;
        pickup.respawnTime = 30f;
        
        go.tag = "Collectible";
    }

    [MenuItem("Tools/Clear Enemy Room")]
    public static void ClearEnemyRoom()
    {
        var existing = GameObject.Find("Sala_Inimigo");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
            Debug.Log("🗑️ Sala do Inimigo removida");
        }
    }
#endif
}