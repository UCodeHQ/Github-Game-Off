using UnityEngine;
using System.Collections;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public enum GameState {None, PreRound, GetReady, Playing, PostRound};
public class GameManager : MonoBehaviour
{   
    public static GameManager Gary;
    public GameState currentState = GameState.None;
    //public Button restart;
    public string scene;
    void Awake()
    {
        if(Gary) Destroy(this.gameObject);
        else 
        {
            Gary = this;
            DontDestroyOnLoad(this.gameObject);
            UpdateUIScore();
            ChangeState(GameState.PreRound);


        }
    }
    void Start()
    {
        //restart.enabled = false;
        ResetRound();
    }



    // Update is called once per frame
    void Update()
    {

    }


    public void UpdateUIScore()
    {
    }

    private void ResetRound()
    {
        StartCoroutine(GetReady(3));
    }

    IEnumerator GetReady(float time)
    {

        bool hadIntro = MuseumIntro.IsPlaying;
        while (MuseumIntro.IsPlaying)
            yield return null;
        if (hadIntro)
            time = 0f;
        ChangeState(GameState.GetReady);



    
        for(int i = 0; i < time; i++)
        {

            yield return new WaitForSeconds(1f);

        }

        ChangeState(GameState.Playing);
        
    }

    public void RestartRound()
    {
        StopAllCoroutines();
        ChangeState(GameState.PreRound);
        Scene active = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        if (active.buildIndex < 0)
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(active.path, new LoadSceneParameters(LoadSceneMode.Single));
        else
#endif
            SceneManager.LoadScene(active.buildIndex);
        StartCoroutine(GetReady(3));
    }

    public GameState GetState()
    {
        return currentState;
    }

    public void ChangeState(GameState state)
    {
        currentState = state;
    }

  


}
