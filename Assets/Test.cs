using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Test : MonoBehaviour
{
    public List<GameObject> vPrefabs;
    public int testCnt = 10;
    private List<GameObject> spawnedObjects = new List<GameObject>();

    // Start is called before the first frame update
    void Start()
    {
        GameApp.URP.ScreenFogOfWarFeature.EnableScreenFogOfWar(true);
        SpawnObjects();
    }

    void SpawnObjects()
    {
        if (vPrefabs == null || vPrefabs.Count == 0)
        {
            Debug.LogError("No prefabs assigned to vPrefabs list!");
            return;
        }

        for (int i = 0; i < testCnt; i++)
        {
            // 随机选择一个prefab
            int prefabIndex = Random.Range(0, vPrefabs.Count);
            GameObject prefab = vPrefabs[prefabIndex];

            // 随机生成位置
            Vector3 randomPosition = GetRandomNavMeshPosition();

            // 创建GameObject
            GameObject spawnedObject = Instantiate(prefab, randomPosition, Quaternion.identity);
            spawnedObjects.Add(spawnedObject);
            spawnedObject.transform.position = randomPosition;

            // 确保有NavMeshAgent组件
            NavMeshAgent agent = spawnedObject.GetComponent<NavMeshAgent>();
            if (agent == null)
            {
                agent = spawnedObject.AddComponent<NavMeshAgent>();
            }
            agent.speed = 30.5f; // 设置移动速度

            // 开始寻路行为
            StartCoroutine(MovementCoroutine(spawnedObject, agent));
        }
    }

    Vector3 GetRandomNavMeshPosition()
    {
        // 生成一个随机位置，确保在导航网格内
        Vector3 randomPosition = transform.position;
        bool foundValidPosition = false;
        
        // 尝试多次生成有效位置
        for (int i = 0; i < 10; i++)
        {
            Vector3 randomDirection = Random.insideUnitSphere * 1000f;
            randomDirection += transform.position;
            NavMeshHit hit;
            
            if (NavMesh.SamplePosition(randomDirection, out hit, 100f, NavMesh.AllAreas))
            {
                randomPosition = hit.position;
                foundValidPosition = true;
                break;
            }
        }
        
        // 如果还是没找到有效位置，使用当前对象位置
        if (!foundValidPosition)
        {
            Debug.LogWarning("Could not find valid NavMesh position, using current position instead.");
        }
        
        return randomPosition;
    }

    IEnumerator MovementCoroutine(GameObject obj, NavMeshAgent agent)
    {
        while (true)
        {
            // 设置随机目标点
            Vector3 targetPosition = GetRandomNavMeshPosition();
            agent.SetDestination(targetPosition);

            // 等待到达目标点
            while (agent.pathPending || agent.remainingDistance > 0.5f)
            {
                yield return null;
            }

            // 待机5-20秒随机时间
            float waitTime = Random.Range(5f, 20f);
            yield return new WaitForSeconds(waitTime);
        }
    }

    public float cameraMoveSpeed = 10f;
    public float cameraRotateSpeed = 100f;

    // Update is called once per frame
    void Update()
    {
        // 相机控制
        CameraControl();
    }

    void CameraControl()
    {
        // 获取主相机
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
            return;

        // WASD移动相机
        float horizontal = Input.GetAxis("Horizontal"); // A/D键
        float vertical = Input.GetAxis("Vertical"); // W/S键
        float upDown = 0f;

        // Q/E键控制上下移动
        if (Input.GetKey(KeyCode.Q))
            upDown = -1f;
        if (Input.GetKey(KeyCode.E))
            upDown = 1f;

        // 计算移动方向
        Vector3 moveDirection = mainCamera.transform.forward * vertical +
                               mainCamera.transform.right * horizontal +
                               mainCamera.transform.up * upDown;

        // 移动相机
        mainCamera.transform.position += moveDirection * cameraMoveSpeed * Time.deltaTime;

        // 鼠标控制相机旋转
        if (Input.GetMouseButton(1)) // 右键拖动
        {
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");

            // 旋转相机
            mainCamera.transform.Rotate(Vector3.up, mouseX * cameraRotateSpeed * Time.deltaTime, Space.World);
            mainCamera.transform.Rotate(Vector3.left, mouseY * cameraRotateSpeed * Time.deltaTime, Space.Self);

            // 限制相机垂直旋转角度
            Vector3 currentRotation = mainCamera.transform.eulerAngles;
            if (currentRotation.x > 80f && currentRotation.x < 180f)
                currentRotation.x = 80f;
            if (currentRotation.x < 280f && currentRotation.x > 180f)
                currentRotation.x = 280f;
            mainCamera.transform.eulerAngles = currentRotation;
        }
    }
}
