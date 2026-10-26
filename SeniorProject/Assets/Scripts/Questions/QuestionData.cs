using System;
using UnityEngine;

public enum QuestionSubject
{
    Mathematics,
    English,
    Science,
    History
}

public enum QuestionDifficulty
{
    Easy,
    Medium,
    Hard
}

[Serializable]
public class QuestionData
{
    public string id;
    public string subject;
    public int gradeLevel;             // Kindergarten = 0, Grade 1 = 1 ... Grade 12 = 12
    public string gradeLabel;
    public string difficulty;           // Easy, Medium, Hard
    [TextArea(2, 5)] public string question;
    public string[] answers;
    public int correctAnswerIndex;       // Zero-based: A = 0, B = 1, C = 2, D = 3
}

[Serializable]
public class QuestionDataCollection
{
    public QuestionData[] questions;
}
