using System.Collections.Generic;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class AIController : MonoBehaviour
{

    //Pseudocode:
    // The cowboy will use an awesome state machine with three states, Roaming, Attacking, Retreating
    // The states are pretty self explanatory
    // In roaming, the cowboy will roam around some pre determined nodes (or it could be random, we'll see)
    // In the attack state, the ai will try and get line of sight with the player to attack them
    // If the cowboy gets hurt, it will try and retreat
    public enum EnemyState
    {
        Roaming,
        Attacking,
        MovingToCover,
        InCover,
        Retreating,
        Died
    }
    private Rigidbody rb;
    private CowboyAnimations cowboyAnimations;
    public EnemyState state;
    [SerializeField] GameObject bulletPrefab;
    Vector3 Cover = Vector3.zero;
    [SerializeField] int currentAmmo;
    private bool isStrafing = false;
    private Vector3 coverVector;
    [Header("Nodes")]
    [SerializeField] List<Transform> navNodes = new List<Transform>();
    private Transform targetNode;
    [SerializeField] private Transform player;

    [Header("Settings")]
    [SerializeField] float moveSpeed = 5.0f;
    [SerializeField] float rotationSpeed = 3.0f;
    [SerializeField] float radiusOfSatisfaction = 1.5f;
    [SerializeField] float reloadSpeed = 3f;
    private float reloadTimer;
    [SerializeField] int ammo = 6;
    // [SerializeField] float bulletSpeed = 5f;
    [SerializeField] float bulletCooldown = 0f;
    [SerializeField] float detectionRange;
    private float timeSincePlrLastSeen = 0f;
    [SerializeField] float secondsToLoseAggro = 5f;
    [SerializeField] float strafeMinTime = 1f;
    [SerializeField] float strafeMaxTime = 3f;
    [SerializeField] float strafeSpeed = 0.2f;
    [SerializeField] public float HP;

    [Header("Avoidance Settings")]
    [SerializeField] LayerMask obstacleLayer;
    [SerializeField] float sensorLength = 5f;
    [SerializeField] float sideSensorLength = 3f;
    [SerializeField] float sideSensorAngle = 30f;
    [SerializeField] float avoidanceForce = 10f;

    private Coroutine activeCoroutine;
    private int strafingDirection; // 0 is right, 1 is left
    private bool strafingWithoutLOS = false;
    private List<Vector3> coverPoints = new List<Vector3>();

    private void Start()
    {
        reloadTimer = reloadSpeed;
        currentAmmo = ammo;
        state = EnemyState.Roaming;
        rb = GetComponent<Rigidbody>();
        cowboyAnimations = GetComponent<CowboyAnimations>();
    }
    // Update is called once per frame
    void FixedUpdate()
    {
        switch (state)
        {
            case EnemyState.Roaming:
                if(targetNode == null)
                {
                  targetNode = GetRandomNode();
                }
                Move(targetNode);
                if (isCloseToObject(targetNode, radiusOfSatisfaction))
                {
                    targetNode = null;
                }
                if(isCloseToObject(player, detectionRange) && HasLOS(player))
                {
                    state = EnemyState.Attacking;
                }
                break;
            case EnemyState.Attacking:
                if (!isCloseToObject(player, detectionRange))
                {
                    // Debug.Log("Far away from player, switching to roaming");
                    state = EnemyState.Roaming;
                    break;
                }
                if (HasLOS(player))
                {
                    Debug.DrawLine(transform.position, player.position, Color.blue);
                    strafingWithoutLOS = false;
                    timeSincePlrLastSeen = 0f;
                    Vector3 direction = (player.position - transform.position).normalized;
                    transform.rotation = Quaternion.LookRotation(direction);
                    if (!isStrafing)
                    {
                        isStrafing = true;
                        strafingDirection = Random.Range(0, 2); // choose a direction to strafe in, 0 is right, left is 1. Also it has to be 2 because unity is NOT INCLUSIVE # not cool
                        float strafeDuration = Random.Range(strafeMinTime, strafeMaxTime);
                        if (strafingDirection == 0)
                        {
                            activeCoroutine = StartCoroutine(Strafe(transform.right, strafeDuration));
                        }
                        else
                        {
                            activeCoroutine = StartCoroutine(Strafe(-transform.right, strafeDuration));
                        }
                    }

                    if (bulletCooldown >= 0) // Still on cooldown
                    {
                        
                        bulletCooldown -= Time.deltaTime;
                        break;
                    }
                    else
                    {
                     
                        ShootPlayer(direction);

                        bulletCooldown = 0.75f; // reset cooldown

                    }
                }
                else
                {
                    Debug.DrawLine(transform.position, player.position, Color.red);
                    if (isStrafing && !strafingWithoutLOS)
                    {
                        strafingWithoutLOS = true;
                        StopCoroutine(activeCoroutine);
                        if(strafingDirection == 0)
                        {
                            float strafeDuration = Random.Range(strafeMinTime, strafeMaxTime);
                            activeCoroutine = StartCoroutine(Strafe(-transform.right, strafeDuration));
                            strafingDirection = 1;
                        }
                        else
                        {
                            float strafeDuration = Random.Range(strafeMinTime, strafeMaxTime);
                            activeCoroutine = StartCoroutine(Strafe(transform.right, strafeDuration));
                            strafingDirection = 0;
                        }
                        return;
                    }
                    //No LOS
                    if(timeSincePlrLastSeen >= secondsToLoseAggro) // The AI hasnt seen the player in a couple seconds, go back to roaming
                    {
                        state = EnemyState.Roaming;
                        timeSincePlrLastSeen = 0f;
                    }
                    else
                    {
                        timeSincePlrLastSeen += Time.deltaTime;
                    }
                }
                break;
            case EnemyState.MovingToCover:
                StopCoroutine(activeCoroutine);
                isStrafing = false;
                if (Cover != Vector3.zero)
                {
                    if (isCloseToObject(Cover, radiusOfSatisfaction))
                    {
                        // Debug.Log("Close to cover, no longer moving");
                        
                        state = EnemyState.InCover;
                    }
                    else
                    {
                        Move(Cover);
                    }
                }
                else
                {
                    float angle = 0;
                    // Debug.Log("No cover, finding areas around with cover");
                    for (int i = 0; i < 12; i++) // Check for cover within a radius of the AI. The for loop checks multiple spots within that radius around the AI
                    {
                        // Debug.Log("Im the for loop that fr runs ong");
                        Vector3 coverIteration = CheckForCover(5f, angle);
                        if (coverIteration != Vector3.zero) // found cover, so add to the list
                        {
                            coverPoints.Add(coverIteration);
                        }
                        angle += 30; // Add 30 degrees to the angle
                    }

                    Vector3 bestCover = Vector3.zero;
                    float closestDistance = 999f;
                    foreach (Vector3 cover in coverPoints)
                    {
                        Vector3 direction = cover - player.position;
                        if (direction.magnitude < closestDistance)
                        {
                            bestCover = cover;
                            closestDistance = direction.magnitude;
                        }
                    }
                    Cover = bestCover;
                    coverPoints.Clear();

                    if (Cover == Vector3.zero)
                    {
                        RunAway(10);
                        // we want to move away but not move TOO far away
                        if (!isCloseToObject(player, 10))
                        {
                            state = EnemyState.InCover;
                        }
                    }
                }

                    break;
            case EnemyState.InCover:
                if(reloadTimer > 0)
                {
                    reloadTimer -= Time.deltaTime;
                    break;
                }
                else
                {
                    // Debug.Log("Switching to attack state");
                    currentAmmo = ammo;
                    reloadTimer = reloadSpeed;
                    state = EnemyState.Roaming;
                    Cover = Vector3.zero;
                }
                break;

        }
    }
    private IEnumerator Strafe(Vector3 direction, float duration)
    {
        float elasped = 0f;
        while(elasped < duration)
        {
            elasped += Time.deltaTime;
            MoveInDirection(direction * strafeSpeed);
            yield return null;
        }
        // finished moving, reset ze BOOL!
        isStrafing = false;
    }

    private void RunAway(int distance)
    {
        Vector3 direction = (transform.position - player.position).normalized;
        Vector3 targetPos = (direction * distance) + transform.position;
        targetPos.y = transform.position.y; // prevent the AI from moving up/down
        Move(targetPos);
        Debug.Log("Running away");
    
    }

    private void ShootPlayer(Vector3 direction)
    {
        if (currentAmmo != 0) // AI still has bullets so fire
        {
            currentAmmo -= 1;
            GameObject newBullet = Instantiate(bulletPrefab, transform.position, transform.rotation);
        }
        else
        {
            state = EnemyState.MovingToCover;
        }
    }
    private Vector3 CheckForCover(float radius, float angle)
    {

        Vector3 Cover = GetPointOnCircumference(angle, radius);
        // Debug.Log("Current cover:" + Cover);
        RaycastHit hit;
        // Vector3 directionToTarget = (player.transform.position - Cover);

        if(Physics.Linecast(Cover, player.position, out hit))
        {
            if (hit.collider.CompareTag("Player"))
            {
                return Vector3.zero; // No cover found, keep moving
            }
            else
            {
                if (Physics.Linecast(Cover, transform.position, out hit))
                {
                    if (hit.collider.CompareTag("Obstacle"))
                    {
                        return Vector3.zero; // Cover isn't within enemy LoS
                    }
                    else
                    {
                        // Debug.Log("Valid Cover: " + Cover);
                        return Cover;
                    }
                }
            }
        }
        return Vector3.zero;


    }

    Vector3 GetPointOnCircumference(float angle, float radius)
    {
        float radians = angle * Mathf.Deg2Rad;
        float x = transform.position.x + Mathf.Cos(radians) * radius;
        float z = transform.position.z + Mathf.Sin(radians) * radius;

        return new Vector3(x, transform.position.y + 0.4f , z); 
    }
 
    private Transform GetRandomNode()
    {
        int RandomNum = Random.Range(0, navNodes.Count);
        return navNodes[RandomNum];
    }

    private bool isCloseToObject(Transform Object, float range)
    {
        Vector3 DistanceVector = Object.position - transform.position;
        if(DistanceVector.magnitude < range)
        {
            return true; // We are CLOSE to the target and winning
        }
        else
        {
            return false;
        }
    }

    private bool isPlrCLoseToObject(Vector3 position, float range)
    {
        Vector3 DistanceVector = position - player.position;
        if (DistanceVector.magnitude <= range)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    private bool isCloseToObject(Vector3 position, float range) // We override our functions like true chads
    {
        Vector3 DistanceVector = position - transform.position;
        if (DistanceVector.magnitude < range)
        {
            return true; 
        }
        else
        {
            return false;
        }
    }

    private bool HasLOS(Transform player)
    {
        RaycastHit hit;
        if(isCloseToObject(player.position, 50f))
        {
            if (Physics.Linecast(transform.position, player.position, out hit))
            {
                if (hit.collider.CompareTag("Player"))
                {
                    return true;
                }
            }
        }

        return false;
    }
    private void Move(Vector3 target)
    {
        if (target == null) return;
        Vector3 direction = (target - transform.position).normalized;
        Vector3 newDirection = CalculateAvoidance(direction);
        if (newDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(newDirection);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
        }

        MoveInDirection(transform.forward * moveSpeed);
    }
    private void Move(Transform target) 
    {
        if (target == null) return;
        Vector3 direction = (target.position - transform.position).normalized;
        Vector3 newDirection = CalculateAvoidance(direction);
        if (newDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(newDirection);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));

        }

        MoveInDirection(transform.forward * moveSpeed);
    }

    private void MoveInDirection(Vector3 velocity)
    {
        rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);

        if (cowboyAnimations != null)
        {
            cowboyAnimations.SetMovement(velocity);
        }
    }

    Vector3 CalculateAvoidance(Vector3 desiredDirection)
    {
        Vector3 steering = Vector3.zero;
        bool obstacleHit = false;
        
        // defining all the three rays
        Vector3 origin = transform.position + transform.forward * 0.5f; // forward front facing ray
        Vector3 leftRayDirection = Quaternion.Euler(0, -sideSensorAngle, 0) * transform.forward;
        Vector3 rightRayDirection = Quaternion.Euler(0, sideSensorAngle, 0) * transform.forward;

        RaycastHit hit;

        // if the forward ray hits something, steer away from that
        if(Physics.Raycast(origin, transform.forward, out hit, sensorLength, obstacleLayer))
        {
            obstacleHit = true;
            steering += hit.normal * avoidanceForce;
            Debug.DrawLine(origin, hit.point, Color.red);
        }
        else
        {
            Debug.DrawRay(origin, transform.forward * sensorLength, Color.green);
        }

        if (Physics.Raycast(origin, leftRayDirection, out hit, sideSensorLength, obstacleLayer))
        {
            obstacleHit = true;
            steering += transform.right * avoidanceForce * (1 - (hit.distance / sideSensorLength)); // adds a push to the agent in the opposite direction, the 1-(hit.distance / sideSensorLength) is a weight which scales depending on the distance to the wall
            Debug.DrawLine(origin, hit.point, Color.red);
        }
        else
        {
            Debug.DrawRay(origin, leftRayDirection * sideSensorLength, Color.green);
        }

        if(Physics.Raycast(origin, rightRayDirection, out hit, sideSensorLength, obstacleLayer))
        {
            obstacleHit = true;
            steering -= transform.right * avoidanceForce * (1 - (hit.distance / sideSensorLength)); // same logic but negative!
            Debug.DrawLine(origin, hit.point, Color.red);

        }
        else
        {
            Debug.DrawRay(origin, rightRayDirection * sideSensorLength, Color.green);
        }

        if (obstacleHit)
        {
            return (desiredDirection + steering).normalized;
        }

        return desiredDirection;


    }
}
