using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class TextManager : MonoBehaviour
{
    public float charsPerSecond = 70f;

    public IEnumerator PlayTypewriter(string fullText, TMP_Text dialogueText)
    {
        dialogueText.text = fullText;
        dialogueText.ForceMeshUpdate();

        int totalVisible = dialogueText.textInfo.characterCount;
        dialogueText.maxVisibleCharacters = 0;

        float elapsed = 0f;
        int prevCount = 0;

        while (dialogueText.maxVisibleCharacters < totalVisible)
        {
            elapsed += Time.deltaTime;
            int count = Mathf.Clamp(Mathf.FloorToInt(elapsed * charsPerSecond), 0, totalVisible);

            if (count > prevCount)
            {
                dialogueText.maxVisibleCharacters = count;
                prevCount = count;
            }

            yield return null;
        }

        yield return null;
    }
}
