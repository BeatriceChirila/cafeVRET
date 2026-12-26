using System;
using System.Collections;
using UnityEngine;

public class BaristaCoffeePrep : MonoBehaviour
{
    public Transform espressoMachine;  // Drag your espresso machine from the Hierarchy
    public Animator baristaAnimator;   // Optional: Roth's Animator
    public AudioSource espressoAudio;  // Drag your espresso machine AudioSource here

    public float prepDuration = 6.5f;  // How long she stays turned back making coffee
    public float turnSpeed = 3f;

    private AvatarGaze avatarGaze;
    private bool isPreparing;

    void Awake()
    {
        avatarGaze = GetComponent<AvatarGaze>();
    }

    public void StartCoffeePrep(Action onComplete = null)
    {
        if (!isPreparing)
            StartCoroutine(PrepareCoffeeRoutine(onComplete));
    }

    private IEnumerator PrepareCoffeeRoutine(Action onComplete)
    {
        isPreparing = true;

        // Remember her current facing direction and pause AvatarGaze
        Quaternion returnRotation = transform.rotation;
        bool hadGaze = avatarGaze != null && avatarGaze.enabled;
        if (hadGaze) avatarGaze.enabled = false;

        // 1. Turn toward the espresso machine
        if (espressoMachine != null)
        {
            Vector3 dirToMachine = espressoMachine.position - transform.position;
            dirToMachine.y = 0f;

            if (dirToMachine.sqrMagnitude > 0.001f)
            {
                yield return RotateTo(Quaternion.LookRotation(dirToMachine));
            }
        }

        // 2. Wait while "making" the coffee
        if (baristaAnimator != null)
            baristaAnimator.SetBool("MakingCoffee", true);
        if (espressoAudio != null)
            espressoAudio.Play();

        yield return new WaitForSeconds(prepDuration);

        if (espressoAudio != null)
            espressoAudio.Stop();
        if (baristaAnimator != null)
            baristaAnimator.SetBool("MakingCoffee", false);

        // 3. Turn back toward the customer
        yield return RotateTo(returnRotation);

        // 4. Resume AvatarGaze and tell DialogueManager the cup is ready
        if (hadGaze) avatarGaze.enabled = true;
        isPreparing = false;
        onComplete?.Invoke();
    }

    private IEnumerator RotateTo(Quaternion targetRotation)
    {
        float speed = Mathf.Max(turnSpeed, 0.5f);
        float elapsed = 0f;

        while (Quaternion.Angle(transform.rotation, targetRotation) > 1f && elapsed < 2.5f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                Time.deltaTime * speed
            );
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.rotation = targetRotation;
    }
}