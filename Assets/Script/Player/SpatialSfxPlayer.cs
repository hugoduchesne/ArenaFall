using UnityEngine;

public static class SpatialSfxPlayer
{
    public static void PlayClipAtPosition(
        AudioClip clip,
        Vector3 position,
        float volume,
        float minDistance = 1f,
        float maxDistance = 20f
    )
    {
        if (clip == null || volume <= 0f)
            return;

        GameObject tempAudioObject = new GameObject("SpatialSFX");
        tempAudioObject.transform.position = position;

        AudioSource audioSource = tempAudioObject.AddComponent<AudioSource>();
        audioSource.clip = clip;
        audioSource.volume = Mathf.Clamp01(volume);
        audioSource.pitch = Random.Range(0.95f, 1.05f);
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = minDistance;
        audioSource.maxDistance = maxDistance;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.playOnAwake = false;
        audioSource.loop = false;

        audioSource.Play();

        Object.Destroy(tempAudioObject, clip.length + 0.1f);
    }
}