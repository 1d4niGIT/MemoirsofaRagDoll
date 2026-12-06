using MoreMountains.Tools;
using UnityEngine;

public class PlayerSoundController : MonoBehaviour
{

    public AudioSource audioSource; //sonidos bluequeados (osea que se reproducen constantemente) Nicolas F.
    private AudioSource sfxSource; //sonidos para las habiliades 




   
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
    private float minStopTime; 
   
    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponentInChildren<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
            
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.volume = audioSource.volume;
            sfxSource.spatialBlend = audioSource.spatialBlend = 0f; 
            sfxSource.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
        

    }
    public void playCaminar()
    {

        if (audioSource.isPlaying && audioSource.clip == Caminar) return;
        if (audioSource.isPlaying && audioSource.clip == Caminar) return;

        audioSource.clip = Caminar;
        audioSource.loop = true;
        audioSource.time = 0.15f; //Con esto se salta el silencio pequeño del archivo
        audioSource.Play();

        minStopTime = Time.time + 0.18f;
    }
    public void stopCaminar(bool force = false)   //Esto es para que no solo haya un loop constante, sino que también para detener el sonido cuando se acabe la acción Nicolas F.
    {
        if (audioSource == null) return;
        if (!force && Time.time < minStopTime) return; 


        if (audioSource.isPlaying && audioSource.clip == Caminar)
        {
            
            audioSource.Stop();
            audioSource.loop = false;
        }
       
    }
    public void playPlanear()
    {
        if (audioSource == null || Planear == null) return;
        if (audioSource.isPlaying && audioSource.clip == Planear) return;

        audioSource.clip = Planear;
        audioSource.loop = true;
        audioSource.Play();
    
    
    }

    public void stopPlanear()
    {
        if (audioSource == null) return;

        if(audioSource.isPlaying && audioSource.clip == Planear)
        {
            audioSource.Stop();
            audioSource.loop = false;
        }


    }




    public void playSaltar()
    {
      stopCaminar(true); //Cortar los sonidos de pasos al dar el salto Nicolas F.
        if (sfxSource != null && Saltar != null)
            sfxSource.PlayOneShot(Saltar);
    }
    public void playCaida()
    {
        if (sfxSource != null && Caida != null)
            sfxSource.PlayOneShot(Caida);
    }
    public void playLanzarBalanceo()
    {
       if (sfxSource != null && LanzarBalanceo != null)
        sfxSource.PlayOneShot(LanzarBalanceo);
    }
    public void playEnganchadoBalanceo()
    {
        if (sfxSource != null && EnganchadoBalanceo != null)
        sfxSource.PlayOneShot(EnganchadoBalanceo);
    }
   
    public void playAgarrarObjeto()
    {
        if (sfxSource != null && AgarrarObjeto != null)
        sfxSource.PlayOneShot(AgarrarObjeto);
    }
    public void playAgarrarObjetoEspecial()
    {
        if (sfxSource != null && AgarrarObjetoEspecial != null)
            sfxSource.PlayOneShot(AgarrarObjetoEspecial);
    }
    public void playMuerte()
    {
        if (sfxSource != null && Muerte != null)
            sfxSource.PlayOneShot(Muerte);
    }
    public void playEsconderse()
    {
        if (sfxSource != null && Esconderse != null)
            sfxSource.PlayOneShot(Esconderse);
    }

}
