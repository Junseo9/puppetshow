using DG.Tweening;
using JetBrains.Annotations;
using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Runtime.CompilerServices;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
[Serializable]
public class BasicData
{
    public EventData[] Events;
}
[Serializable]
public class EventData
{
    public string type;
    public ArgsType[] args;
}
[Serializable]
public class ArgsType
{
    public string text;
    public string speaker;
    public float duration;
}
[Serializable]
public class DialogueData
{
    public BasicData[] lines;
}

public class GameManager : MonoBehaviour
{
    public TextManager textManager;
    public TMP_Text textUI;
    public GameObject Text;
    public GameObject Ziral_Prefab;
    public GameObject Current_Ziral;
    public GameObject Girl;
    public GameObject[] Girls;
    public GameObject Curtain;
    public ControllPlayer controllPlayer;
    public TMP_Text CutSceneText;
    public GameObject CutScene1Image;
    public SpriteRenderer fade_black;
    public Image Text_background;
    public GameObject TextBox;
    public GameObject[] CoffinObjects;
    public GameObject PlayerControl;
    public CoffinManager coffinManager;
    public CountScore countScore;
    public GameObject Background2;
    public GameObject Background1;
    public GameObject coffin_inside;
    public GameObject CutScene2;
    public GameObject CutScene3;
    public Light2D GlobalLight;
    public Light2D Spotlight;
    public Transform Head;
    public Transform Body;
    public Transform GirlHand;
    public Transform NewCoffin;
    public Transform GirlPuppet;
    public Sprite[] PuppetSprites;
    public AudioClip Bgm1;
    public AudioClip Bgm2;
    public AudioClip Bgm3;
    public AudioClip BgmAfter;
    public AudioClip[] PuppetBreakSfx;
    public float camSize = 8.5f;
    public Vector3 camPos = new Vector3(0f, 0f, -10f);
    public float slowInSpeeds = 0.2f;
    public float CC = -0.2f;

    private struct Rec
    {
        public TargetJoint2D j;
        public Vector2 p;
    }

    private float total_score = 0;
    private Transform spotT;
    private HingeJoint2D neckH;
    private Vector3 bodyOff;
    private TargetJoint2D handJ;
    private float hForce, hFreq, hDamp;
    private Vector3 boxPos;
    private bool isRenard;
    private Rigidbody2D[] rbs;
    private Vector3[] initPos;
    private Quaternion[] initRot;
    private Vector3 barPos;
    private Vector3 girlPos;
    private Sprite bg1Sp;
    private Sprite puppetSp;
    private Sprite cut1Sp;
    private Vector2 downBgPos;
    private Vector2 cutTxtPos;
    private float initCamSize;
    private Vector3 initCamPos;
    private Vector3 initCutCanvasPos;
    private Vector3 initCutCanvasScale;
    private readonly List<Rec> recs = new();
    private bool isRec;
    private bool isRep;
    private Coroutine repCo;
    private Coroutine formCo;
    private int hitCnt;
    private int sfxIdx;
    private AudioSource bgmSrc;
    private AudioSource sfxSrc;

    private void Start()
    {
        bgmSrc = gameObject.AddComponent<AudioSource>();
        bgmSrc.spatialBlend = 0f;
        bgmSrc.loop = true;
        sfxSrc = gameObject.AddComponent<AudioSource>();
        sfxSrc.spatialBlend = 0f;
        if (TextBox != null) boxPos = TextBox.transform.position;
        if (PlayerControl != null) barPos = PlayerControl.transform.position;
        if (Girl != null) girlPos = Girl.transform.position;
        if (Background1 != null) bg1Sp = Background1.GetComponent<SpriteRenderer>().sprite;
        if (GirlPuppet != null) puppetSp = GirlPuppet.GetComponent<SpriteRenderer>().sprite;
        if (CutScene1Image != null) cut1Sp = CutScene1Image.GetComponent<SpriteRenderer>().sprite;
        PlayBgm(Bgm1);
        if (Text_background != null) downBgPos = Text_background.rectTransform.anchoredPosition;
        if (CutSceneText != null) cutTxtPos = CutSceneText.rectTransform.anchoredPosition;
        if (Current_Ziral != null)
        {
            rbs = Current_Ziral.GetComponentsInChildren<Rigidbody2D>(true);
            initPos = new Vector3[rbs.Length];
            initRot = new Quaternion[rbs.Length];
            for (int i = 0; i < rbs.Length; i++)
            {
                initPos[i] = rbs[i].transform.position;
                initRot[i] = rbs[i].transform.rotation;
            }
        }
        StartCoroutine(Process());
    }

    private void FixedUpdate()
    {
        if (isRec && controllPlayer != null && controllPlayer.activeJoint != null)
        {
            recs.Add(new Rec { j = controllPlayer.activeJoint, p = controllPlayer.activeJoint.target });
        }
    }

    private void LateUpdate()
    {
        if (spotT != null && Spotlight != null)
        {
            Spotlight.transform.position = new Vector3(spotT.position.x, spotT.position.y, 0f);
        }
    }

    private IEnumerator SIbal()
    {
        controllPlayer.ResetAnchor();
        if (Current_Ziral != null)
        {
            foreach (var rb in Current_Ziral.GetComponentsInChildren<Rigidbody2D>())
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
        }
        controllPlayer.JointsAngular();
        yield return new WaitForSecondsRealtime(0.8f);
        controllPlayer.ResetJointsAngular();
    }

    private IEnumerator Process()
    {
        StartCoroutine(ChangeGirlForm(5));
        SetTrueCutScene1Resource();
        yield return StartCoroutine(PlayLine("The story begins in a funeral parlor…", CutSceneText));
        yield return StartCoroutine(PlayLine("Young Agnès, you go to your rest, taking all our sins and sorrows with you.", CutSceneText));
        CutScene1ResourceFade();
        SetTextUI(false);
        yield return new WaitForSecondsRealtime(1.5f);
        upingCurtain();
        yield return new WaitForSecondsRealtime(1f);
        StartCoroutine(CoffinBehave());
        yield return new WaitForSecondsRealtime(1f);
        StartCoroutine(SIbal());
        yield return new WaitForSecondsRealtime(1.2f);
        DownsideText(true);
        StartCoroutine(textManager.PlayTypewriter("Control the jester and smash the coffin!", CutSceneText));
        StartCoroutine(SIbal());
        controllPlayer.CanHandle = true;
        recs.Clear();
        isRec = true;
        yield return new WaitForSecondsRealtime(3f);
        StartCoroutine(textManager.PlayTypewriter("You can control jester with click!", CutSceneText));
        Girl.SetActive(true);
        yield return new WaitUntil(() => coffinManager.IsLimit);
        isRec = false;
        DownsideText(false);
        controllPlayer.CanHandle = false;
        StartCoroutine(CoffinBehave2());
        yield return StartCoroutine(SIbal());
        StartCoroutine(ChangeGirlForm(0));
        Girl.transform.DOMove(new Vector3(2.51f, -1.58f, 0), 0.2f);
        SetTextUI(true);
        yield return StartCoroutine(PlayLine("...", textUI));
        yield return StartCoroutine(PlayLine("I was rehearsing. I'll be lying in there soon enough.", textUI));
        yield return StartCoroutine(PlayLine("People have knocked on my coffin to wake me before, but you're the first to smash it to pieces.", textUI));
        yield return StartCoroutine(PlayLine("Does it displease you that I adorned my coffin with every flower you ever gave me? Or…", textUI));
        yield return StartCoroutine(PlayLine("Do you want me to live?", textUI));
        SetTextUI(false);
        Spot(Body != null ? Body : Current_Ziral.transform, true);
        controllPlayer.CanHandle = true;
        DownsideText(true);
        StartCoroutine(textManager.PlayTypewriter("Make the jester nod like mad!(Only up - and - down movement is enabled. Refusal is refused.)", CutSceneText));
        controllPlayer.ResetUpDown();
        controllPlayer.asdas = true;
        yield return new WaitUntil(() => controllPlayer.IsUpAndDown);
        StartCoroutine(SIbal());
        controllPlayer.CanHandle = false;
        controllPlayer.asdas = false;
        Spot(null, false);
        DownsideText(false);
        SetTextUI(true);
        yield return StartCoroutine(PlayLine("So that's how badly you want me to live...", textUI));
        yield return StartCoroutine(PlayLine("Even God wishes me dead. Illness has plagued me since I was a child, and now my days are numbered...", textUI));
        yield return StartCoroutine(PlayLine("A jester can make a fool of a king, but even a jester can't defy God.", textUI));
        yield return StartCoroutine(PlayLine("Isn't that right? There's no way for me to live, is there ?", textUI));

        Spot(Body != null ? Body : Current_Ziral.transform, true);
        DownsideText(true);
        SetTextUI(false);
        StartCoroutine(textManager.PlayTypewriter("Move the jester however you like. Shake him from side to side, make him flail wildly, anything goes.", CutSceneText));
        controllPlayer.CanHandle = true;
        countScore.goCount = true;
        yield return new WaitUntil(() => countScore.totalscore > 150);
        controllPlayer.CanHandle = false;
        countScore.goCount = false;
        StartCoroutine(SIbal());
        Spot(null, false);
        DownsideText(false);
        SetTextUI(true);
        StartCoroutine(ChangeGirlForm(4));
        yield return StartCoroutine(PlayLine("Hee hee...", textUI));
        yield return StartCoroutine(PlayLine("Ha ha ha! The nerve of you!", textUI));
        yield return StartCoroutine(PlayLine("Always putting up a fight, as though you could wriggle out of God's grasp...", textUI));
        StartCoroutine(ChangeGirlForm(0));
        yield return StartCoroutine(PlayLine("Even my name means lamb. I was marked for the altar from the start.", textUI));
        yield return StartCoroutine(PlayLine("And your name is...?", textUI));
        SetTextUI(false);
        controllPlayer.CanHandle = true;
        yield return new WaitForSecondsRealtime(2.5f);
        controllPlayer.CanHandle = false;
        StartCoroutine(SIbal());
        SetTextUI(true);
        yield return StartCoroutine(PlayLine("It seems you can't speak.", textUI));
        yield return StartCoroutine(PlayLine("Then allow me to give you a name. Renard. It means fox.", textUI));
        yield return StartCoroutine(PlayLine("Like the clever, cunning fox in a fairy tale...", textUI));
        yield return StartCoroutine(PlayLine("I should have liked a life like that myself. I’ll leave it to you.", textUI));
        yield return StartCoroutine(PlayLine("So, Renard, what cunning trick have you in mind to defy God?", textUI));
        SetTextUI(false);
        Spot(GirlHand != null ? GirlHand : Girl.transform, true);
        DownsideText(true);
        StartCoroutine(textManager.PlayTypewriter("Control the jester to take her hand.", CutSceneText));
        controllPlayer.CanHandle = true;
        yield return StartCoroutine(HoldHand());
        controllPlayer.CanHandle = false;
        Spot(null, false);
        SetTextUI(true);
        DownsideText(false);
        yield return StartCoroutine(PlayLine("...", textUI));
        yield return StartCoroutine(PlayLine("Are you taking me somewhere?", textUI));
        SetTextUI(false);
        downingCurtain();
        yield return new WaitForSecondsRealtime(2.4f);

        ResetZiral();
        SetDarkBg();
        upingCurtain();
        yield return new WaitForSecondsRealtime(1f);

        StartCoroutine(ChangeGirlForm(2));
        SetTextUI(true);
        yield return StartCoroutine(PlayLine("Puppetry. The forbidden art of making puppets for an eternal puppet show...", textUI));
        yield return StartCoroutine(PlayLine("It takes the soul from the body and binds it to something lifeless.", textUI));
        yield return StartCoroutine(PlayLine("You expect me to believe such a ridiculous story?", textUI));

        SetTextUI(false);
        yield return StartCoroutine(PlayCut2());

        Spot(Head != null ? Head : Current_Ziral.transform, true);
        DownsideText(true);
        StartCoroutine(textManager.PlayTypewriter("Tug on the jester’s head!", CutSceneText));
        controllPlayer.CanHandle = true;
        yield return StartCoroutine(PopHead());

        DownsideText(false);
        SetTextUI(true);
        StartCoroutine(ChangeGirlForm(3));
        yield return StartCoroutine(PlayLine("...?!", textUI));

        yield return StartCoroutine(ReturnHead());
        controllPlayer.CanHandle = false;
        StartCoroutine(SIbal());
        Spot(null, false);

        StartCoroutine(ChangeGirlForm(1));
        yield return StartCoroutine(PlayLine("...Good heavens.", textUI));
        yield return StartCoroutine(PlayLine("So that's why you never speak. You never had vocal cords to begin with.", textUI));
        yield return StartCoroutine(PlayLine("I wonder how old your body is.", textUI));
        yield return StartCoroutine(PlayLine("I suppose there's little point in counting the years when you're a puppet.", textUI));
        yield return StartCoroutine(PlayLine("How I envy that body...", textUI));
        yield return StartCoroutine(PlayLine("Oh, Renard, I should hate to spend eternity as a plain little jester puppet,", textUI));
        yield return StartCoroutine(PlayLine("flailing about as you do!", textUI));

        SetTextUI(false);
        Spot(Body != null ? Body : Current_Ziral.transform, true);
        DownsideText(true);
        StartCoroutine(textManager.PlayTypewriter("Move the jester to show off just how much he flails?", CutSceneText));
        controllPlayer.CanHandle = true;
        countScore.goCount = true;
        float flailTarget1 = countScore.totalscore + 120f;
        yield return new WaitUntil(() => countScore.totalscore > flailTarget1);
        controllPlayer.CanHandle = false;
        countScore.goCount = false;
        StartCoroutine(SIbal());
        Spot(null, false);
        DownsideText(false);

        SetTextUI(true);
        StartCoroutine(ChangeGirlForm(4));
        yield return StartCoroutine(PlayLine("Ahahaha! I'm only teasing!", textUI));
        StartCoroutine(ChangeGirlForm(0));
        yield return StartCoroutine(PlayLine("But... Renard, what have you been doing all those years?", textUI));

        SetTextUI(false);
        Spot(Body != null ? Body : Current_Ziral.transform, true);
        DownsideText(true);
        StartCoroutine(textManager.PlayTypewriter("Move the jester again!", CutSceneText));
        controllPlayer.CanHandle = true;
        countScore.goCount = true;
        float flailTarget2 = countScore.totalscore + 100f;
        yield return new WaitUntil(() => countScore.totalscore > flailTarget2);
        controllPlayer.CanHandle = false;
        countScore.goCount = false;
        StartCoroutine(SIbal());
        Spot(null, false);
        DownsideText(false);

        SetTextUI(true);
        yield return StartCoroutine(PlayLine("Making people laugh, as always?", textUI));
        yield return StartCoroutine(PlayLine("Then what do you do when nobody's watching? Have you ever imagined a life beyond being a jester?", textUI));

        SetTextUI(false);
        yield return StartCoroutine(Blackout());

        SetTextUI(true);
        yield return StartCoroutine(PlayLine("Of course. You're a jester puppet, after all.", textUI));
        yield return StartCoroutine(PlayLine("All I've ever thought about is what I ought to do before I die.", textUI));
        yield return StartCoroutine(PlayLine("With so little time left, I thought I had to do something that mattered.", textUI));
        yield return StartCoroutine(PlayLine("But if I could live forever... I could spend my whole life doing nothing.", textUI));
        yield return StartCoroutine(PlayLine("I could leave a book half-read and finish it some other day. Nothing in the world would be urgent.", textUI));
        yield return StartCoroutine(PlayLine("Hee hee… Imagine that. Death has been chasing me, and now I might get to be lazy. How wonderful!", textUI));
        yield return StartCoroutine(PlayLine("...A body like that. A life like that.", textUI));
        yield return StartCoroutine(PlayLine("Renard, do you want me to become a puppet?", textUI));
        yield return StartCoroutine(PlayLine("Then could you make me the finest puppet there ever was?", textUI));
        yield return StartCoroutine(PlayLine("And please, no flopping about like a rag doll.", textUI));

        SetTextUI(false);
        Spot(Body != null ? Body : Current_Ziral.transform, true);
        DownsideText(true);
        StartCoroutine(textManager.PlayTypewriter("Nod as hard as you can! Once again, refusal is refused.", CutSceneText));
        controllPlayer.ResetUpDown();
        controllPlayer.CanHandle = true;
        controllPlayer.asdas = true;
        yield return new WaitUntil(() => controllPlayer.IsUpAndDown);
        StartCoroutine(SIbal());
        controllPlayer.CanHandle = false;
        controllPlayer.asdas = false;
        Spot(null, false);
        DownsideText(false);

        SetTextUI(true);
        StartCoroutine(ChangeGirlForm(4));
        yield return StartCoroutine(PlayLine("Ahaha! I'll look forward to it.", textUI));
        SetTextUI(false);
        downingCurtain();
        yield return new WaitForSecondsRealtime(1.2f);

        DownsideText(true);
        yield return StartCoroutine(PlayLine("The girl’s illness worsened until all she could do was wait for death to come.", CutSceneText));
        yield return StartCoroutine(PlayLine("Young Agnès, taking all our sins and sorrows with you—", CutSceneText));
        DownsideText(false);

        ResetZiral();
        SetFuneralBg();
        upingCurtain();
        yield return new WaitForSecondsRealtime(1f);

        SetTextUI(true);
        yield return StartCoroutine(PlayLine("Renard, have you come to make up for smashing my coffin last time?", textUI));
        SetTextUI(false);

        Spot(NewCoffin != null ? NewCoffin : coffinManager.transform, true);
        yield return StartCoroutine(OpenCoffin());
        StartCoroutine(SIbal());
        Spot(null, false);

        yield return StartCoroutine(PlayCut3());

        SetTextUI(true);
        StartCoroutine(ChangeGirlForm(1));
        yield return StartCoroutine(PlayLine("...!", textUI));
        yield return StartCoroutine(PlayLine("It's me... without a trace of illness or a hint that I'll ever grow old.", textUI));
        yield return StartCoroutine(PlayLine("What a lovely puppet...", textUI));
        StartCoroutine(ChangeGirlForm(4));
        yield return StartCoroutine(PlayLine("Hee hee… I won't be able to dance like you in this body, though.", textUI));
        yield return StartCoroutine(PlayLine("The joints are much too stiff. I suppose that hardly matters...", textUI));
        StartCoroutine(ChangeGirlForm(0));
        yield return StartCoroutine(PlayLine("But now that I'm really looking at it...", textUI));
        yield return StartCoroutine(PlayLine("They say goodbyes are hard.", textUI));
        yield return StartCoroutine(PlayLine("I never thought I'd be sad to part with someone I'd resented all my life.", textUI));
        yield return StartCoroutine(PlayLine("I've resented my body all my life...", textUI));
        yield return StartCoroutine(PlayLine("And now I'm saying goodbye to its warmth forever. This hand will grow cold, too.", textUI));
        yield return StartCoroutine(PlayLine("Would you hold my hand?", textUI));

        SetTextUI(false);
        Spot(GirlHand != null ? GirlHand : Girl.transform, true);
        DownsideText(true);
        StartCoroutine(textManager.PlayTypewriter("Control the jester to take her hand.", CutSceneText));
        controllPlayer.CanHandle = true;
        yield return StartCoroutine(HoldHand());
        controllPlayer.CanHandle = false;
        Spot(null, false);
        DownsideText(false);

        SetTextUI(true);
        yield return StartCoroutine(PlayLine("A puppet's hand really is cold. Soon I won't be able to tell that yours is.", textUI));

        DropHand();
        StartCoroutine(SIbal());
        yield return StartCoroutine(PlayLine("Well, then... shall we begin the spell...?", textUI));
        SetTextUI(false);

        Spot(GirlPuppet != null ? GirlPuppet : Girl.transform, true);
        DownsideText(true);
        StartCoroutine(textManager.PlayTypewriter("Don't let the puppet break.", CutSceneText));
        controllPlayer.CanHandle = true;

        StartReplay();

        yield return StartCoroutine(HitWait(1));
        SetTextUI(true);
        StartCoroutine(ChangeGirlForm(1));
        yield return StartCoroutine(AutoLine("Oh! Be careful!", textUI, 0.9f));
        SetTextUI(false);

        yield return StartCoroutine(HitWait(2));
        SetTextUI(true);
        StartCoroutine(ChangeGirlForm(3));
        yield return StartCoroutine(AutoLine("Renard? Renard! Stop!", textUI, 0.9f));
        SetTextUI(false);

        yield return StartCoroutine(HitWait(3));
        SetTextUI(true);
        yield return StartCoroutine(AutoLine("If this is a joke, it isn't funny. This time it really isn't funny!", textUI, 1.1f));
        SetTextUI(false);

        yield return StartCoroutine(HitWait(4));
        SetTextUI(true);
        yield return StartCoroutine(AutoLine("You made that body for me!", textUI, 0.9f));
        yield return StartCoroutine(AutoLine("You know how long I've been waiting for this!!!", textUI, 1.1f));
        SetTextUI(false);

        BreakAll();
        DownsideText(false);
        SetTextUI(true);
        yield return StartCoroutine(PlayLine("...", textUI));
        yield return StartCoroutine(PlayLine("I'm really going to die now. There's no way out.", textUI));
        yield return StartCoroutine(PlayLine("No… no… I’m scared… Why did you do it?", textUI));
        yield return StartCoroutine(PlayLine("If you won't do it, I'll find a puppet myself... and then... again...", textUI));

        controllPlayer.CanHandle = false;
        StartCoroutine(SIbal());
        FreezeRenard();

        yield return StartCoroutine(RenardLine("Agnès."));
        yield return StartCoroutine(PlayLine("...?", textUI));
        yield return StartCoroutine(RenardLine("You asked me what I do when no one is watching."));
        yield return StartCoroutine(PlayLine("...You could speak all along?", textUI));
        yield return StartCoroutine(RenardLine("A jester is made to stir the crowd to laughter. A puppet is made to move beneath another’s hand."));
        yield return StartCoroutine(RenardLine("Puppets fashioned for a play without end can never cast off the purpose they were made to serve."));
        yield return StartCoroutine(PlayLine("But I'll die if things go on like this!", textUI));
        yield return StartCoroutine(RenardLine("Poor Agnès. You'll never finish that book you left half-read."));
        yield return StartCoroutine(RenardLine("You'll never see next year's flowers bloom."));
        yield return StartCoroutine(RenardLine("But only those born of flesh and blood enter the world with no part written for them!"));
        yield return StartCoroutine(RenardLine("Child, dear child! Let your death serve no purpose. Let no purpose bind you for eternity!"));
        yield return StartCoroutine(RenardLine("If this shadow has offended, Think but this, and all is mended,"));
        yield return StartCoroutine(RenardLine("That you have but slumbered here, While these visions did appear."));

        Tween curtainTween = Curtain.transform.DOMoveY(0f, 6f).SetEase(Ease.Linear);
        yield return StartCoroutine(PlayLine("No! I don't want to die!", textUI));
        yield return StartCoroutine(PlayLine("Please don't let it end like this! Is this really the end?!", textUI));
        yield return StartCoroutine(PlayLine("Please, one more time! Just once more!!", textUI));

        SetTextUI(false);
        yield return curtainTween.WaitForCompletion();
        yield return new WaitForSecondsRealtime(0.5f);

        ResetZiral();
        ResetOpening();
        upingCurtain();
        yield return new WaitForSecondsRealtime(1.2f);

        DownsideText(true);
        yield return StartCoroutine(PlayLine("The story ends in a funeral parlor…", CutSceneText));
        yield return StartCoroutine(PlayLine("Young Agnès, you go to your rest, taking all our sins and sorrows with you.", CutSceneText));
        DownsideText(false);

        yield return StartCoroutine(ZoomOutCam());

        DownsideText(true);
        yield return StartCoroutine(PlayLine("The ending felt a little strange, didn't it?", CutSceneText));
        yield return StartCoroutine(PlayLine("A puppet speaking without vocal cords? What a ridiculous story.", CutSceneText));
        yield return StartCoroutine(PlayLine("The spell worked that day. The jester didn't suddenly smash my puppet, either.", CutSceneText));
        yield return StartCoroutine(PlayLine("Ever since, I’ve neither grown old nor fallen ill… and all I can do now is put on this puppet show.", CutSceneText));
        yield return StartCoroutine(PlayLine("They say your whole life flashes before your eyes just before you die.", CutSceneText));
        yield return StartCoroutine(PlayLine("That moment never came for me. This puppet show is how I see it all again.", CutSceneText));
        yield return StartCoroutine(PlayLine("On some days I don't take the jester's hand. On others I don't follow him.", CutSceneText));
        yield return StartCoroutine(PlayLine("Sometimes I even let him break my puppet, as you saw just now. Was that going too far?", CutSceneText));
        yield return StartCoroutine(PlayLine("I change it a little each time, hoping to find the most beautiful way it could have ended.", CutSceneText));

        yield return StartCoroutine(PlayLine("My puppet show goes on forever, you see. The lives of those who watch it are all too short.", CutSceneText));
        yield return StartCoroutine(PlayLine("Dear guest, would you like to go on forever, too?", CutSceneText));
        yield return StartCoroutine(PlayLine("Hee hee… As it happens, I have a rather cunning trick of my own.", CutSceneText));
        yield return StartCoroutine(PlayLine("I’ll tell you all about it once the next performance is over.", CutSceneText));
        yield return StartCoroutine(PlayLine("Now then, where shall we start changing the story this time?", CutSceneText));
        DownsideText(false);

        yield return StartCoroutine(ZoomInCam());
        if (Curtain != null) Curtain.SetActive(true);
        downingCurtain();
        yield return new WaitForSecondsRealtime(3.2f);

        upingCurtain();
        yield return new WaitForSecondsRealtime(1.2f);

        DownsideText(true);
        yield return StartCoroutine(PlayLine("The story begins in a funeral parlor…", CutSceneText));
        DownsideText(false);

        EndLoop();
    }

    private IEnumerator RenardLine(string msg)
    {
        SetSpeaker(true);
        yield return StartCoroutine(textManager.PlayTypewriter(msg, textUI));
        yield return new WaitUntil(() => Mouse.current.leftButton.wasPressedThisFrame);
        yield return new WaitUntil(() => Mouse.current.leftButton.wasReleasedThisFrame);
    }

    private IEnumerator PlayLine(string msg, TMP_Text target)
    {
        if (target == textUI) SetSpeaker(false);
        yield return StartCoroutine(textManager.PlayTypewriter(msg, target));
        yield return new WaitUntil(() => Mouse.current.leftButton.wasPressedThisFrame);
        yield return new WaitUntil(() => Mouse.current.leftButton.wasReleasedThisFrame);
    }

    private IEnumerator AutoLine(string msg, TMP_Text target, float holdTime = 1.0f)
    {
        if (target == textUI) SetSpeaker(false);
        yield return StartCoroutine(textManager.PlayTypewriter(msg, target));
        yield return new WaitForSecondsRealtime(holdTime);
    }

    private void SetSpeaker(bool renard)
    {
        if (isRenard == renard) return;
        isRenard = renard;
        if (TextBox != null)
        {
            TextBox.transform.DOMoveX(renard ? boxPos.x - 0.5f : boxPos.x, 0.2f);
            TextBox.GetComponent<SpriteRenderer>().flipX = renard;
        }
        textUI.color = renard ? new Color(0.55f, 0.1f, 0.1f) : Color.black;
    }

    private IEnumerator CoffinBehave2()
    {
        yield return null;
        PlayerControl.transform.DOMoveX(-2.918f, 1f).SetEase(Ease.InSine);
        Current_Ziral.transform.DOMoveX(-5.03f, 1.2f).SetEase(Ease.InSine);
    }
    private IEnumerator HoldHand()
    {
        if (GirlHand == null || Current_Ziral == null)
        {
            yield return new WaitUntil(() => Mouse.current.leftButton.wasPressedThisFrame);
            yield return new WaitUntil(() => Mouse.current.leftButton.wasReleasedThisFrame);
            yield break;
        }

        var parts = Current_Ziral.GetComponentsInChildren<Rigidbody2D>();
        while (handJ == null)
        {
            foreach (var rb in parts)
            {
                if (Vector2.Distance(rb.position, GirlHand.position) <= 0.9f)
                {
                    if (controllPlayer.activeJoint != null) { controllPlayer.activeJoint.enabled = false; controllPlayer.activeJoint = null; }
                    handJ = rb.GetComponent<TargetJoint2D>();
                    if (handJ != null)
                    {
                        rb.linearVelocity = Vector2.zero;
                        rb.angularVelocity = 0f;
                        hForce = handJ.maxForce;
                        hFreq = handJ.frequency;
                        hDamp = handJ.dampingRatio;
                        handJ.anchor = Vector2.zero;
                        handJ.target = GirlHand.position;
                        handJ.maxForce = 2000f;
                        handJ.frequency = 15f;
                        handJ.dampingRatio = 1f;
                        handJ.enabled = true;
                    }
                    yield break;
                }
            }
            yield return null;
        }
    }

    private IEnumerator CoffinBehave()
    {
        yield return null;
        Girl.SetActive(false);
        PlayerControl.transform.DOMoveX(1.132f, 1f).SetEase(Ease.InSine);
        Current_Ziral.transform.DOMoveX(-1.04f, 1.2f).SetEase(Ease.InSine);
    }

    private void SetTextUI(bool b)
    {
        int a = b ? 1 : 0;
        TextBox.GetComponent<SpriteRenderer>().DOFade(a, 0.5f);
        textUI.DOFade(a, 0.5f);
    }

    private void SetTrueCutScene1Resource()
    {
        fade_black.gameObject.SetActive(true);
        fade_black.DOFade(0, 0.4f);
        CutScene1Image.SetActive(true);
    }
    private void PlayBgm(AudioClip clip)
    {
        if (bgmSrc == null || clip == null) return;
        if (bgmSrc.clip == clip && bgmSrc.isPlaying) return;
        float vol = bgmSrc.volume > 0.01f ? bgmSrc.volume : 1f;
        bgmSrc.DOKill();
        if (bgmSrc.isPlaying)
        {
            bgmSrc.DOFade(0f, 0.4f).OnComplete(() =>
            {
                bgmSrc.clip = clip;
                bgmSrc.Play();
                bgmSrc.DOFade(vol, 0.5f);
            });
        }
        else
        {
            bgmSrc.clip = clip;
            bgmSrc.volume = vol;
            bgmSrc.Play();
        }
    }


    private void CutScene1ResourceFade()
    {
        CutScene1Image.GetComponent<SpriteRenderer>().DOFade(0, 0.5f);
        DownsideText(false);
    }

    private void DownsideText(bool b)
    {
        int i = b ? 1 : 0;
        Text_background.DOFade(i, 0.5f);
        CutSceneText.DOFade(i, 0.5f);
    }

    private IEnumerator ChangeGirlForm(int index)
    {
        if (formCo != null) StopCoroutine(formCo);
        formCo = StartCoroutine(GirlSpin(index));
        yield return formCo;
    }

    private IEnumerator GirlSpin(int index)
    {
        float slowInSpeed = 0.5f;
        float delta = 0f;
        float C = 1.00001f;
        bool swapped = false;

        while (!swapped)
        {
            delta += Time.deltaTime;
            slowInSpeed *= Mathf.Exp(C * delta);
            Girl.transform.Rotate(Vector3.up, slowInSpeed * delta, Space.Self);
            if (slowInSpeed > slowInSpeeds)
            {
                swapped = true;
                for (int k = 0; k < Girls.Length; k++)
                {
                    if (Girls[k] != null) Girls[k].SetActive(k == index);
                }
            }
            yield return null;
        }

        float remain = 360f - Girl.transform.eulerAngles.y;
        float rotated = 0f;

        while (rotated < remain)
        {
            float t = rotated / Mathf.Max(1f, remain);
            float step = Mathf.Lerp(1080f, 360f, t) * Time.deltaTime;
            if (rotated + step >= remain) step = remain - rotated;
            Girl.transform.Rotate(Vector3.up, step, Space.Self);
            rotated += step;
            yield return null;
        }

        Girl.transform.rotation = Quaternion.identity;
        formCo = null;
    }

    private void Spot(Transform target, bool on)
    {
        spotT = on ? target : null;
        if (GlobalLight != null) DOTween.To(() => GlobalLight.intensity, v => GlobalLight.intensity = v, on ? 0.2f : 1f, 0.4f);
        if (Spotlight != null) DOTween.To(() => Spotlight.intensity, v => Spotlight.intensity = v, on ? 1.5f : 0f, 0.4f);
    }

    private void SetZiral()
    {
        GameObject newZiral = Instantiate(Ziral_Prefab, Current_Ziral.transform.position, Quaternion.identity);
        Current_Ziral.SetActive(false);
        Current_Ziral = newZiral;
    }
    private IEnumerator PopHead()
    {
        if (Head == null || Body == null)
        {
            yield return new WaitUntil(() => Mouse.current.leftButton.wasPressedThisFrame);
            yield return new WaitUntil(() => Mouse.current.leftButton.wasReleasedThisFrame);
            yield break;
        }

        neckH = Head.GetComponent<HingeJoint2D>();
        if (neckH == null) neckH = Body.GetComponent<HingeJoint2D>();
        if (neckH == null) yield break;

        neckH.autoConfigureConnectedAnchor = false;
        bodyOff = Body.position - Head.position;

        yield return new WaitUntil(() =>
            controllPlayer.activeJoint != null &&
            controllPlayer.activeJoint.transform == Head &&
            Vector2.Distance(controllPlayer.activeJoint.target, Head.position) > 1.2f);

        neckH.enabled = false;
    }

    private void downingCurtain()
    {
        Curtain.transform.DOMoveY(0, 1.5f);
    }

    private void upingCurtain()
    {
        Curtain.transform.DOMoveY(10, 1.5f);
    }
    private void PlayBreakSfx()
    {
        if (sfxSrc == null || PuppetBreakSfx == null || PuppetBreakSfx.Length == 0) return;
        var clip = PuppetBreakSfx[sfxIdx % PuppetBreakSfx.Length];
        sfxIdx++;
        if (clip == null) return;
        sfxSrc.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
        sfxSrc.PlayOneShot(clip);
    }

    private void SetDarkBg()
    {
        coffin_inside.SetActive(false);
        coffinManager.gameObject.SetActive(false);
        Background1.GetComponent<SpriteRenderer>().sprite = Background2.GetComponent<SpriteRenderer>().sprite;
        PlayBgm(Bgm2);
    }

    private void StopJoints()
    {
        isRep = false;
        if (repCo != null) { StopCoroutine(repCo); repCo = null; }
        controllPlayer.CanHandle = false;
        if (controllPlayer.activeJoint != null) { controllPlayer.activeJoint.enabled = false; controllPlayer.activeJoint = null; }
        if (Current_Ziral == null) return;
        foreach (var tj in Current_Ziral.GetComponentsInChildren<TargetJoint2D>(true)) tj.enabled = false;
    }

    private IEnumerator Cut(GameObject cut)
    {
        if (cut == null || CutScene1Image == null) yield break;
        CutScene1Image.SetActive(true);
        var sr = CutScene1Image.GetComponent<SpriteRenderer>();
        sr.sprite = cut.GetComponent<SpriteRenderer>().sprite;
        sr.DOFade(1, 0.5f);
        yield return new WaitForSecondsRealtime(3f);
        sr.DOFade(0, 0.5f);
        yield return new WaitForSecondsRealtime(0.5f);
    }

    private IEnumerator PlayCut2()
    {
        yield return StartCoroutine(Cut(CutScene2));
    }

    private IEnumerator ReturnHead()
    {
        if (Head == null || Body == null || neckH == null) yield break;

        yield return new WaitUntil(() => controllPlayer.activeJoint == null || !Mouse.current.leftButton.isPressed);
        controllPlayer.CanHandle = false;

        var list = Current_Ziral.GetComponentsInChildren<Rigidbody2D>();
        foreach (var rb in list)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        Vector3 d = (Head.position + bodyOff) - Body.position;
        foreach (var rb in list)
        {
            if (rb.transform != Head) rb.transform.DOMove(rb.transform.position + d, 0.35f).SetEase(Ease.OutBack);
        }
        yield return new WaitForSecondsRealtime(0.36f);

        Physics2D.SyncTransforms();
        foreach (var rb in list) rb.bodyType = RigidbodyType2D.Dynamic;
        neckH.enabled = true;
    }

    private IEnumerator Blackout()
    {
        float vol = bgmSrc != null ? bgmSrc.volume : 1f;
        if (GlobalLight != null) GlobalLight.intensity = 0.08f;
        if (bgmSrc != null) bgmSrc.volume = 0f;
        yield return new WaitForSecondsRealtime(1.5f);
        if (GlobalLight != null) DOTween.To(() => GlobalLight.intensity, v => GlobalLight.intensity = v, 1f, 1.0f).SetEase(Ease.InOutQuad);
        if (bgmSrc != null) bgmSrc.DOFade(vol, 1.0f);
        yield return new WaitForSecondsRealtime(1.0f);
    }

    private void SetFuneralBg()
    {
        if (Background1 != null && bg1Sp != null) Background1.GetComponent<SpriteRenderer>().sprite = bg1Sp;
        SetGirlForm(0);
        if (Girl != null) Girl.SetActive(true);
        PlayBgm(Bgm3);
    }

    private void SetGirlForm(int idx)
    {
        if (Girls == null || idx < 0 || idx >= Girls.Length) return;
        for (int i = 0; i < Girls.Length; i++) if (Girls[i] != null) Girls[i].SetActive(i == idx);
        if (Girl != null) Girl.transform.rotation = Quaternion.identity;
    }

    private IEnumerator OpenCoffin()
    {
        if (NewCoffin != null) NewCoffin.gameObject.SetActive(true);
        controllPlayer.CanHandle = true;

        if (NewCoffin == null || Current_Ziral == null)
        {
            yield return new WaitUntil(() => Mouse.current.leftButton.wasPressedThisFrame);
            yield return new WaitUntil(() => Mouse.current.leftButton.wasReleasedThisFrame);
            controllPlayer.CanHandle = false;
            yield break;
        }

        var parts = Current_Ziral.GetComponentsInChildren<Rigidbody2D>();
        while (true)
        {
            foreach (var rb in parts)
            {
                if (Vector2.Distance(rb.position, NewCoffin.position) <= 1.2f)
                {
                    controllPlayer.CanHandle = false;
                    yield break;
                }
            }
            yield return null;
        }
    }

    private IEnumerator PlayCut3()
    {
        if (NewCoffin != null) NewCoffin.gameObject.SetActive(false);
        if (GirlPuppet != null) GirlPuppet.gameObject.SetActive(true);
        if (CutScene1Image == null || cut1Sp == null) yield break;
        CutScene1Image.SetActive(true);
        var sr = CutScene1Image.GetComponent<SpriteRenderer>();
        sr.sprite = cut1Sp;
        sr.DOFade(1, 0.5f);
        yield return new WaitForSecondsRealtime(3f);
        sr.DOFade(0, 0.5f);
        yield return new WaitForSecondsRealtime(0.5f);
    }
    private IEnumerator ReplayLoop()
    {
        int loop = 0;
        TargetJoint2D last = null;

        while (isRep)
        {
            loop++;
            float s = Mathf.Min(1f, 0.35f + loop * 0.25f);

            if (recs.Count > 0)
            {
                for (int i = 0; i < recs.Count && isRep; i++)
                {
                    var f = recs[i];
                    if (f.j == null) continue;
                    if (last != null && last != f.j && last != controllPlayer.activeJoint) last.enabled = false;
                    if (s >= 0.85f && controllPlayer.activeJoint != null && controllPlayer.activeJoint != f.j)
                    {
                        controllPlayer.activeJoint.enabled = false;
                        controllPlayer.activeJoint = null;
                    }
                    f.j.enabled = true;
                    f.j.target = GirlPuppet != null ? Vector2.Lerp(f.p, GirlPuppet.position, s * 0.65f) : f.p;
                    last = f.j;
                    yield return new WaitForFixedUpdate();
                }
            }
            else if (Body != null && GirlPuppet != null)
            {
                var tj = Body.GetComponent<TargetJoint2D>();
                if (tj != null) { tj.enabled = true; tj.target = GirlPuppet.position; last = tj; }
                yield return new WaitForFixedUpdate();
            }
            else yield return new WaitForFixedUpdate();
        }
        if (last != null) last.enabled = false;
    }
    private void ResetZiral()
    {
        DropHand();
        StopJoints();
        controllPlayer.ResetAnchor();
        if (PlayerControl != null) PlayerControl.transform.position = barPos;
        if (rbs == null) return;

        for (int i = 0; i < rbs.Length; i++)
        {
            if (rbs[i] == null) continue;
            rbs[i].linearVelocity = Vector2.zero;
            rbs[i].angularVelocity = 0f;
            rbs[i].bodyType = RigidbodyType2D.Dynamic;
            rbs[i].transform.SetPositionAndRotation(initPos[i], initRot[i]);
            rbs[i].position = initPos[i];
            rbs[i].rotation = initRot[i].eulerAngles.z;
        }
        if (neckH != null) neckH.enabled = true;
        Physics2D.SyncTransforms();
    }
    private void DropHand()
    {
        if (handJ == null) return;
        handJ.maxForce = hForce;
        handJ.frequency = hFreq;
        handJ.dampingRatio = hDamp;
        handJ.enabled = false;
        handJ = null;
    }

    private void StartReplay()
    {
        hitCnt = 0;
        sfxIdx = 0;
        isRep = true;
        if (repCo != null) StopCoroutine(repCo);
        repCo = StartCoroutine(ReplayLoop());
    }

    private void SetBreakImg(int idx)
    {
        if (GirlPuppet == null || PuppetSprites == null || PuppetSprites.Length == 0) return;
        var sp = PuppetSprites[Mathf.Clamp(idx, 0, PuppetSprites.Length - 1)];
        if (sp != null) GirlPuppet.GetComponent<SpriteRenderer>().sprite = sp;
    }

    private IEnumerator HitWait(int cnt)
    {
        if (GirlPuppet == null || Current_Ziral == null)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            hitCnt = cnt;
            yield break;
        }

        var parts = Current_Ziral.GetComponentsInChildren<Rigidbody2D>();
        float t = 0f;
        TargetJoint2D slamJoint = null;

        while (hitCnt < cnt)
        {
            t += Time.deltaTime;
            foreach (var rb in parts)
            {
                if (Vector2.Distance(rb.position, GirlPuppet.position) <= 1.15f && rb.linearVelocity.magnitude >= 3.5f)
                {
                    hitCnt++;
                    SetBreakImg(hitCnt - 1);
                    GirlPuppet.DOShakePosition(0.25f, 0.25f);
                    PlayBreakSfx();
                    if (slamJoint != null) slamJoint.enabled = false;
                    yield break;
                }
            }

            if (t >= 3.0f && Body != null)
            {
                slamJoint = Body.GetComponent<TargetJoint2D>();
                if (slamJoint != null)
                {
                    slamJoint.enabled = true;
                    slamJoint.target = GirlPuppet.position;
                }
                if (Vector2.Distance(Body.position, GirlPuppet.position) <= 1.35f || t >= 4.5f)
                {
                    hitCnt = cnt;
                    SetBreakImg(hitCnt - 1);
                    GirlPuppet.DOShakePosition(0.25f, 0.25f);
                    PlayBreakSfx();
                    if (slamJoint != null) slamJoint.enabled = false;
                    yield break;
                }
            }
            yield return null;
        }
    }

    private void BreakAll()
    {
        StopJoints();
        StartCoroutine(SIbal());
        Spot(null, false);

        if (GirlPuppet != null)
        {
            PlayBreakSfx();
            if (PuppetSprites != null && PuppetSprites.Length >= 5)
            {
                SetBreakImg(PuppetSprites.Length - 1);
                GirlPuppet.DOShakePosition(0.35f, 0.4f);
            }
            else GirlPuppet.DOShakePosition(0.35f, 0.4f).OnComplete(() => GirlPuppet.gameObject.SetActive(false));
        }

        if (Text_background != null)
        {
            Text_background.rectTransform.DOShakeRotation(0.3f, 25f);
            Text_background.rectTransform.DOAnchorPosY(downBgPos.y - 450f, 0.7f).SetEase(Ease.InQuad);
        }
        if (CutSceneText != null)
        {
            CutSceneText.rectTransform.DOShakeRotation(0.3f, 25f);
            CutSceneText.rectTransform.DOAnchorPosY(cutTxtPos.y - 450f, 0.7f).SetEase(Ease.InQuad);
        }
    }

    private void FreezeRenard()
    {
        StopJoints();
    }

    private void SlowCurtain()
    {
        Curtain.transform.DOMoveY(1.5f, 7.5f).SetEase(Ease.Linear);
    }

    private void ResetOpening()
    {
        if (Background1 != null && bg1Sp != null) Background1.GetComponent<SpriteRenderer>().sprite = bg1Sp;
        if (coffin_inside != null) coffin_inside.SetActive(true);
        if (coffinManager != null)
        {
            coffinManager.gameObject.SetActive(true);
            coffinManager.ResetCoffin();
        }
        if (GirlPuppet != null)
        {
            if (puppetSp != null) GirlPuppet.GetComponent<SpriteRenderer>().sprite = puppetSp;
            GirlPuppet.gameObject.SetActive(false);
        }
        if (Girl != null) Girl.transform.position = girlPos;
        SetGirlForm(5);

        if (Text_background != null) { Text_background.rectTransform.anchoredPosition = downBgPos; Text_background.rectTransform.localRotation = Quaternion.identity; }
        if (CutSceneText != null) { CutSceneText.rectTransform.anchoredPosition = cutTxtPos; CutSceneText.rectTransform.localRotation = Quaternion.identity; }
    }

    private IEnumerator ZoomOutCam()
    {
        if (Curtain != null) Curtain.SetActive(false);
        PlayBgm(BgmAfter);
        if (Camera.main != null)
        {
            initCamSize = Camera.main.orthographicSize;
            initCamPos = Camera.main.transform.position;
            float scaleRatio = camSize / initCamSize;
            Vector3 camDelta = new Vector3(camPos.x - initCamPos.x, camPos.y - initCamPos.y, 0f);

            Camera.main.DOOrthoSize(camSize, 2.0f).SetEase(Ease.InOutQuad);
            Camera.main.transform.DOMove(camPos, 2.0f).SetEase(Ease.InOutQuad);

            Canvas cutCanvas = CutSceneText != null ? CutSceneText.GetComponentInParent<Canvas>() : null;
            if (cutCanvas != null && cutCanvas.renderMode == RenderMode.WorldSpace)
            {
                initCutCanvasPos = cutCanvas.transform.position;
                initCutCanvasScale = cutCanvas.transform.localScale;
                cutCanvas.transform.DOMove(initCutCanvasPos + camDelta, 2.0f).SetEase(Ease.InOutQuad);
                cutCanvas.transform.DOScale(initCutCanvasScale * scaleRatio, 2.0f).SetEase(Ease.InOutQuad);
            }
        }
        yield return new WaitForSecondsRealtime(2.0f);
    }

    private IEnumerator ZoomInCam()
    {
        if (Camera.main != null && initCamSize > 0f)
        {
            Camera.main.DOOrthoSize(initCamSize, 1.5f).SetEase(Ease.InOutQuad);
            Camera.main.transform.DOMove(initCamPos, 1.5f).SetEase(Ease.InOutQuad);

            Canvas cutCanvas = CutSceneText != null ? CutSceneText.GetComponentInParent<Canvas>() : null;
            if (cutCanvas != null && cutCanvas.renderMode == RenderMode.WorldSpace)
            {
                cutCanvas.transform.DOMove(initCutCanvasPos, 1.5f).SetEase(Ease.InOutQuad);
                cutCanvas.transform.DOScale(initCutCanvasScale, 1.5f).SetEase(Ease.InOutQuad);
            }
        }
        yield return new WaitForSecondsRealtime(1.5f);
    }

    private void EndLoop()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
