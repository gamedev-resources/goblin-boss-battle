using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEngine.Video;

public partial class Encounter
{
    [Header("Opening Cutscene")]
    [SerializeField, Tooltip("Import a video into Assets/Battle/Cutscenes and assign it here.")]
    VideoClip openingCutscene;

    VideoPlayer cutscenePlayer;
    VisualElement cutsceneOverlay;
    Image cutsceneImage;
    float cutsceneDeadline;

    void PlayOpeningCutscene()
    {
        if(!openingCutscene) return;

        cutsceneOverlay=new VisualElement();
        cutsceneOverlay.style.backgroundColor=Color.black;
        cutsceneOverlay.StretchToParentSize();
        root.Add(cutsceneOverlay);
        cutsceneImage=new Image { scaleMode=ScaleMode.ScaleToFit };
        cutsceneImage.StretchToParentSize();
        cutsceneOverlay.Add(cutsceneImage);

        player.OpeningCutscenePlaying=true;
        Time.timeScale=0;
        cutsceneDeadline=Time.realtimeSinceStartup+15;
        cutscenePlayer=gameObject.AddComponent<VideoPlayer>();
        cutscenePlayer.playOnAwake=false;
        cutscenePlayer.clip=openingCutscene;
        cutscenePlayer.renderMode=VideoRenderMode.APIOnly;
        cutscenePlayer.audioOutputMode=VideoAudioOutputMode.Direct;
        cutscenePlayer.timeUpdateMode=VideoTimeUpdateMode.UnscaledGameTime;
        cutscenePlayer.waitForFirstFrame=true;
        if(openingCutscene.audioTrackCount>0)
        {
            cutscenePlayer.controlledAudioTrackCount=1;
            cutscenePlayer.EnableAudioTrack(0,true);
        }
        cutscenePlayer.prepareCompleted+=StartCutsceneVideo;
        cutscenePlayer.loopPointReached+=FinishCutsceneVideo;
        cutscenePlayer.errorReceived+=CutsceneError;
        cutscenePlayer.Prepare();
    }

    void StartCutsceneVideo(VideoPlayer source)=>source.Play();

    void UpdateOpeningCutscene()
    {
        if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)
        {
            EndOpeningCutscene();
            return;
        }
        if(cutscenePlayer.frame>=0 && cutscenePlayer.texture)
            cutsceneImage.image=cutscenePlayer.texture;
        else if(cutsceneImage.image==null && Time.realtimeSinceStartup>=cutsceneDeadline)
            CutsceneError(cutscenePlayer,"Timed out waiting for the first frame.");
    }

    void FinishCutsceneVideo(VideoPlayer source)=>EndOpeningCutscene();

    void CutsceneError(VideoPlayer source,string error)
    {
        Debug.LogWarning($"Opening cutscene: {error}",this);
        EndOpeningCutscene();
    }

    void EndOpeningCutscene()
    {
        if(!cutscenePlayer) return;
        var video=cutscenePlayer;
        cutscenePlayer=null;
        video.prepareCompleted-=StartCutsceneVideo;
        video.loopPointReached-=FinishCutsceneVideo;
        video.errorReceived-=CutsceneError;
        cutsceneOverlay.RemoveFromHierarchy();
        cutsceneImage.image=null;
        video.Stop();
        Destroy(video);
        if(player) player.OpeningCutscenePlaying=false;
        Time.timeScale=1;
    }
}
