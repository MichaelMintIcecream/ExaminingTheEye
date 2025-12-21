using UnityEngine;

public class NameHandler : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public GameObject[] gameObjects;

    public void changeScroll(int index){
        if (index == 0){
            gameObjects[0].SetActive(true);
            gameObjects[1].SetActive(false);
        }
        else if (index == 1){
            gameObjects[1].SetActive(true);
            gameObjects[0].SetActive(false);
        }
    }
}
