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
    public int zombiesRemaining;
    public bool isSurvival = true;
    public TMP_Text messageText, winText, deathText, enemiesRemainingText;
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
        winText.enabled = false;
        deathText.enabled = false;
        //restart.enabled = false;
        if(!isSurvival) enemiesRemainingText.enabled = false;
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
        deathText.enabled = false;
        winText.enabled = false;
        ChangeState(GameState.GetReady);

        messageText.enabled = true;

    
        for(int i = 0; i < time; i++)
        {
            messageText.text = (time-i).ToString();
            yield return new WaitForSeconds(1f);

        }
        messageText.text = "GO";
        yield return new WaitForSeconds(1f);

        messageText.enabled = false;
        
        ChangeState(GameState.Playing);
        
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
