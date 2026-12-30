using UnityEngine;
public partial class MidnightGame : MonoBehaviour
{
    public StealthGame.PlayerMovement player;
    public Vector3[] points;
    public GameObject[] models;
    public AudioClip[] sounds;
    public Font font;
    public Shader shader;
    public int chapter;
    [SerializeField] bool practice;
    public Transform authoredSeal;
    public Transform authoredExit;
    public Transform[] authoredHideSpots;
}
