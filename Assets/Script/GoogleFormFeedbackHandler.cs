using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

using UnityEngine.Networking;

public class GoogleFormFeedbackHandler : MonoBehaviour
{
    [SerializeField] private InputField usernameInputField;
    [SerializeField] private InputField emailInputField;
    [SerializeField] private InputField feedbackInputField;
    [SerializeField] private Text Successful;

    [SerializeField] private float successDuration = 3f;


    private string _username;
    private string _email;
    private string _feedback;
    private string _gameName;


    private static string base_url = "https://docs.google.com/forms/u/0/d/e/1FAIpQLSfvntB0jtrTjUSfBzeKh4qO9cMq792WdNfnMwv-AkmwKKqXZA/formResponse";

    private static string username_field = "entry.2109400607";
    private static string email_field = "entry.186076520";
    private static string feedback_field = "entry.1322622687";
    private static string game_field = "entry.225529229";

    public void Send()
    {
        Debug.Log("Submit button clicked");
        _username = usernameInputField.text;
        _email = emailInputField.text;
        _feedback = feedbackInputField.text;
        //change this to your game name
        _gameName = "Bubble Tapper";

        StartCoroutine(Post());
    }

    private IEnumerator Post()
    {
        Debug.Log("Sending request");
        WWWForm form = new WWWForm();
        form.AddField(username_field, _username);
        form.AddField(email_field, _email);
        form.AddField(feedback_field, _feedback);
        form.AddField(game_field, _gameName);


        using UnityWebRequest www = UnityWebRequest.Post(base_url, form);
        yield return www.SendWebRequest();

        if(www.result == UnityWebRequest.Result.ConnectionError)
        {
            Debug.Log(www.error);
        }
        else
        {
            Debug.Log("Success");
            StartCoroutine(ShowSuccessMessage("Submitted Successfully!"));
        }
    }
    private IEnumerator ShowSuccessMessage(string message)
    {
        Successful.text = message;
        yield return new WaitForSeconds(successDuration);
        Successful.text = "";

    }


}
