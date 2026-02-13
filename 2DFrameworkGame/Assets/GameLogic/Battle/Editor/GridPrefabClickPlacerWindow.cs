#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GridPrefabClickPlacerWindow : EditorWindow
{
    private enum GridPlane
    {
        XY,
        XZ,
        YZ,
    }

    [SerializeField] private Grid _grid;
    [SerializeField] private GameObject _prefab;
    [SerializeField] private Transform _parent;
    [SerializeField] private GridPlane _plane = GridPlane.XY;
    [SerializeField] private Vector3 _positionOffset;
    [SerializeField] private bool _alignRotationToGrid = true;

    private bool _isPlacing;

    [MenuItem("Tools/Grid Prefab Click Placer")]
    public static void Open()
    {
        GetWindow<GridPrefabClickPlacerWindow>("Grid Prefab Placer");
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui -= _OnSceneGUI;
        if (_isPlacing) SceneView.duringSceneGui += _OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= _OnSceneGUI;
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("开启后：在 Scene 视图左键点击，即会在 Grid 的格子中心生成 Prefab（编辑器模式下）。按 Esc 退出放置模式。", MessageType.Info);

        using (new EditorGUILayout.VerticalScope("box"))
        {
            _grid = (Grid)EditorGUILayout.ObjectField("Grid", _grid, typeof(Grid), true);
            _prefab = (GameObject)EditorGUILayout.ObjectField("Prefab", _prefab, typeof(GameObject), false);
            _parent = (Transform)EditorGUILayout.ObjectField("Parent(可选)", _parent, typeof(Transform), true);
            _plane = (GridPlane)EditorGUILayout.EnumPopup("Grid Plane", _plane);
            _positionOffset = EditorGUILayout.Vector3Field("Position Offset", _positionOffset);
            _alignRotationToGrid = EditorGUILayout.ToggleLeft("Rotation Align To Grid", _alignRotationToGrid);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            GUI.enabled = _grid != null && _prefab != null;

            if (!_isPlacing)
            {
                if (GUILayout.Button("Start Placing")) _SetPlacing(true);
            }
            else
            {
                if (GUILayout.Button("Stop Placing")) _SetPlacing(false);
            }

            GUI.enabled = true;

            if (GUILayout.Button("Pick Parent From Selection"))
            {
                _parent = Selection.activeTransform;
                Repaint();
            }
        }

        if (_isPlacing)
        {
            EditorGUILayout.HelpBox("放置模式已开启：Scene 视图左键放置；Esc 退出。", MessageType.None);
        }
    }

    private void _SetPlacing(bool value)
    {
        if (_isPlacing == value) return;

        _isPlacing = value;
        SceneView.duringSceneGui -= _OnSceneGUI;
        if (_isPlacing) SceneView.duringSceneGui += _OnSceneGUI;

        SceneView.RepaintAll();
        Repaint();
    }

    private void _OnSceneGUI(SceneView sceneView)
    {
        if (!_isPlacing) return;
        if (_grid == null || _prefab == null) return;

        var e = Event.current;
        if (e == null) return;

        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
        {
            _SetPlacing(false);
            e.Use();
            return;
        }

        // 避免和 Scene 视图的 Alt 操作冲突
        if (e.alt) return;

        // 提示文本
        Handles.BeginGUI();
        GUILayout.BeginArea(new Rect(10, 10, 360, 40), EditorStyles.helpBox);
        GUILayout.Label("Grid Prefab Placer：左键放置 / Esc 退出", EditorStyles.boldLabel);
        GUILayout.EndArea();
        Handles.EndGUI();

        // 抢占控制权，防止点击时选中场景物体
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

        if (e.type == EventType.MouseDown && e.button == 0)
        {
            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (_TryGetHitPointOnGridPlane(ray, out var hitPoint))
            {
                var cell = _grid.WorldToCell(hitPoint);
                var placePos = _grid.GetCellCenterWorld(cell) + _positionOffset;

                var parent = _parent != null ? _parent : Selection.activeTransform;
                var rotation = _alignRotationToGrid ? _grid.transform.rotation : Quaternion.identity;

                _CreatePrefabInstance(placePos, rotation, parent, cell);
            }

            e.Use();
        }
    }

    private bool _TryGetHitPointOnGridPlane(Ray ray, out Vector3 hitPoint)
    {
        var normalLocal = _plane switch
        {
            GridPlane.XY => Vector3.forward,
            GridPlane.XZ => Vector3.up,
            GridPlane.YZ => Vector3.right,
            _ => Vector3.forward
        };

        var normalWorld = _grid.transform.TransformDirection(normalLocal);
        var plane = new Plane(normalWorld, _grid.transform.position);

        if (plane.Raycast(ray, out var distance) && distance >= 0f)
        {
            hitPoint = ray.GetPoint(distance);
            return true;
        }

        hitPoint = default;
        return false;
    }

    private void _CreatePrefabInstance(Vector3 position, Quaternion rotation, Transform parent, Vector3Int cell)
    {
        // 用 PrefabUtility 确保和 prefab 的连接关系正确
        var instanceObj = PrefabUtility.InstantiatePrefab(_prefab) as GameObject;
        if (instanceObj == null) return;

        Undo.RegisterCreatedObjectUndo(instanceObj, "Place Prefab On Grid");

        var t = instanceObj.transform;
        if (parent != null) t.SetParent(parent, true);
        t.SetPositionAndRotation(position, rotation);

        _TryAssignBattleTilePosition(instanceObj, cell);

        Selection.activeGameObject = instanceObj;

        var scene = instanceObj.scene;
        if (scene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }
        else
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
    }

    private void _TryAssignBattleTilePosition(GameObject instanceObj, Vector3Int cell)
    {
        // BattleTile.Position 为只读属性，真实数据在私有序列化字段 _position(Vector2Int)
        var battleTile = instanceObj.GetComponent<GameLogic.Battle.BattleTile>();
        if (battleTile == null) return;

        var tilePos = _plane switch
        {
            GridPlane.XY => new Vector2Int(cell.x, cell.y),
            GridPlane.XZ => new Vector2Int(cell.x, cell.z),
            GridPlane.YZ => new Vector2Int(cell.y, cell.z),
            _ => new Vector2Int(cell.x, cell.y)
        };

        Undo.RecordObject(battleTile, "Set BattleTile Position");

        var so = new SerializedObject(battleTile);
        var sp = so.FindProperty("_position");
        if (sp != null)
        {
            sp.vector2IntValue = tilePos;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(battleTile);
        }
    }
}
#endif
