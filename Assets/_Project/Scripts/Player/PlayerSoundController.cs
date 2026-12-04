using UnityEngine;

public class PlayerSoundController : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip Caminar;
    public AudioClip Saltar;
    public AudioClip Caida;
    public AudioClip LanzarBalanceo;
    public AudioClip EnganchadoBalanceo;
    public AudioClip Planear;
    public AudioClip AgarrarObjeto;
    public AudioClip AgarrarObjetoEspecial;
    public AudioClip Muerte;
    public AudioClip Esconderse;
    
    public void playCaminar()
    {
        audioSource.PlayOneShot(Caminar);
    }






























}
