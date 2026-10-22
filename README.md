# The Archives Beneath

## Educational Multiplayer Game --- Project README

> **Project status:** In development. This document describes the
> project vision, the current question-databank starter implementation,
> known integration points, and planned systems. Features described as
> planned or future work should not be considered complete until they
> are implemented and tested in the Unity project.

## Table of Contents

1.  [Project Overview](#project-overview)
2.  [Design Pillars](#design-pillars)
3.  [World, Lore, and Narrative](#world-lore-and-narrative)
4.  [Core Gameplay Loop](#core-gameplay-loop)
5.  [Subjects and Learning Progression](#subjects-and-learning-progression)
6.  [Question Databank](#question-databank)
7.  [Question System Architecture](#question-system-architecture)
8.  [Data Format and Adding Questions](#data-format-and-adding-questions)
9.  [Progression and Rewards](#progression-and-rewards)
10. [Multiplayer and Adaptive Difficulty](#multiplayer-and-adaptive-difficulty)
11. [User Interface and Accessibility](#user-interface-and-accessibility)
12. [Art Direction and World Building](#art-direction-and-world-building)
13. [Testing and Troubleshooting](#testing-and-troubleshooting)
14. [Known Limitations](#known-limitations)
15. [Development Roadmap](#development-roadmap)
16. [Contributing and Version Control](#contributing-and-version-control)

------------------------------------------------------------------------

## Project Overview

**The Archives Beneath** is an educational multiplayer game concept
built around exploration, knowledge challenges, progression, and
competition. Players explore a fantasy world containing ancient
sanctuaries that preserve the discoveries of past civilizations. Within
these spaces, players answer questions, earn Knowledge, unlock more
challenging learning experiences, and compete in structured trials.

The intended experience combines the appeal of a game world with the
value of educational practice. Learning should be part of the player's
actions and progression rather than feeling like a separate worksheet or
quiz placed inside a game.

The current technical focus covered by this repository/documentation is
the **question databank and the systems that connect questions to the
player's Knowledge amount and interactable learning stations**. The
project is intended to grow into a broader Unity game with exploration,
multiplayer modes, subject-themed environments, progression, and
competitive activities.

### Current implementation scope

The question-databank starter package includes:

-   Four JSON question datasets: Mathematics, English, Science, and
    History/Social Studies.
-   A serializable C# question data model.
-   A `QuestionBank` component that loads datasets and selects questions
    by target grade.
-   A `QuestionPedestal` component that requests a question when a
    player interacts with a station.
-   A stable question-ID index for locating and configuring individual
    questions.

The package expects existing project components such as `QuestionUI`,
`IInteractable`, and `GameManager` to be present and compatible. The
README documents the intended integration, but it does not claim that
every game system, multiplayer feature, UI element, or gameplay mode is
already complete.

## Design Pillars

### 1. Learning through play

Questions are integrated into the game world through pedestals,
stations, trials, and other potential interactables. Correct answers can
award Knowledge and support progression.

### 2. Adaptive challenge

The system uses a player's accumulated Knowledge amount to select an
approximate school-grade level. The current starter implementation maps
Knowledge to Kindergarten through Grade 12. This is a progression
prototype, not a validated assessment of a student's actual academic
ability.

### 3. Player choice

A station can focus on a specific subject, select a question from any
loaded subject, or present a configured question by ID. This allows the
same question infrastructure to support focused practice, mixed-topic
challenges, tutorials, and authored encounters.

### 4. Exploration and discovery

The world is organized around buried archives, sealed chambers, themed
learning spaces, and trials. Discovering knowledge should feel like
discovering a place or overcoming a challenge.

### 5. Competition with purpose

Competitive modes may compare performance, speed, accuracy, or
progression. Competition should reinforce learning rather than reward
guessing alone.

### 6. Expandable content

Questions are stored outside compiled C# logic in JSON files. New
questions can be added and existing questions can be revised without
changing the selection code, provided the data format is preserved.

## World, Lore, and Narrative

### The Living Archive

Long before the current age, ancient civilizations preserved their
discoveries in a vast network of underground sanctuaries known as the
**Living Archive**. These chambers held records of mathematics, history,
science, language, culture, and other disciplines. The Archive was
designed not merely to store information, but to test whether visitors
could understand and apply what they encountered.

As rival factions began fighting over the Archive's power, its guardians
and scholars created the **Concord of Disciplines**. The Concord
attempted to connect different fields of knowledge and prevent any
single faction from controlling them. The effort eventually fractured.
Chambers were sealed, systems were abandoned, and parts of the Archive
became inaccessible.

The surface world grew around the ruins. Forests, villages, grasslands,
and old structures conceal entrances to the deeper network. The buried
system is now beginning to awaken again.

### The Seekers

Players take the role of **Seekers**: explorers who enter the ruins,
uncover the Archive's chambers, collect Knowledge Shards, and attempt
the trials left behind by its creators. They encounter learning
stations, sealed pathways, forgotten mechanisms, and the **Forgotten
Custodians**, remnants of the systems that once protected the Archive.

The Seekers are not only trying to gather information. They must
demonstrate understanding, apply what they learn, and decide how
knowledge should be used or shared.

### The Synthesis

At the center of the Archive is an unfinished system called **the
Synthesis**. It was intended to connect the disciplines into a larger,
unified structure. Its incomplete state provides a long-term narrative
and gameplay goal: progress across multiple subjects may eventually
restore connections between areas and unlock more complex challenges.

### Central theme

> What is the value of knowledge if it is never understood, applied, or
> shared?

This question guides the game's educational design, narrative, and
progression systems.

## Core Gameplay Loop

The intended gameplay loop is:

1.  **Explore** an outdoor ruin, dungeon, archive chamber, or arena.
2.  **Find a learning point**, such as a Knowledge Pedestal or subject
    station.
3.  **Interact** with the station to receive a question or task.
4.  **Answer or complete the challenge.**
5.  **Receive feedback** and, when applicable, earn Knowledge or another
    reward.
6.  **Progress** toward higher-grade question pools, new areas, or
    upgrades.
7.  **Enter trials** that test knowledge, performance, and
    decision-making.
8.  **Return to explore further** or compete with other players.

Not every step is implemented in the question-databank starter package.
The loop is the intended design target for the full game.

## Subjects and Learning Progression

The initial databank is divided into four subject groups.

```text
  -----------------------------------------------------------------------
  Dataset                 Scope                   File
  ----------------------- ----------------------- -----------------------
  Mathematics             Arithmetic, fractions,  `Mathematics.json`
                          algebra, geometry,      
                          probability, calculus,  
                          and statistics          

  English                 Letters, grammar,       `English.json`
                          vocabulary, reading     
                          comprehension, literary 
                          devices, argument, and  
                          analysis                

  Science                 Plants, physical        `Science.json`
                          science, Earth and      
                          space, chemistry,       
                          biology, and related    
                          concepts                

  History                 History, geography,     `History.json`
                          government, civics, and 
                          economics from the      
                          supplied Social Studies 
                          section                 
  -----------------------------------------------------------------------
```

Each starter dataset contains 25 questions, for **100 questions total**.
Questions span Kindergarten through Grade 12, with two questions for
many grade levels and one question for some grade levels depending on
the source content.

### Grade representation

The `gradeLevel` field uses an integer:

```text
  Grade label      `gradeLevel`
  -------------- --------------
  Kindergarten                0
  Grade 1                     1
  Grade 2                     2
  Grade 3                     3
  Grade 4                     4
  Grade 5                     5
  Grade 6                     6
  Grade 7                     7
  Grade 8                     8
  Grade 9                     9
  Grade 10                   10
  Grade 11                   11
  Grade 12                   12
```

### Difficulty labels

The initial difficulty labels are assigned as simple defaults based on
grade bands:

-   **Easy:** Kindergarten through Grade 4
-   **Medium:** Grades 5 through 8
-   **Hard:** Grades 9 through 12

These labels are starter classifications, not official curriculum
ratings or a guarantee that every question in a band has equivalent
difficulty. A future version should evaluate question difficulty
individually, potentially using educator review, answer statistics,
response time, and student performance.

## Question Databank

### Included files

``` text
Datasets/
├── Mathematics.json
├── English.json
├── Science.json
├── History.json
└── QuestionIDIndex.txt

Scripts/
├── QuestionData.cs
├── QuestionBank.cs
├── QuestionPedestal.cs
└── README.md
```

The root README should be placed at the root of the Unity project or
repository. The starter package's own `Scripts/README.md` contains
concise setup notes specific to the databank.

### Stable question IDs

Every question has a stable ID that can be used to find it without
depending on its position in a file. Examples:

-   `MATH-01`
-   `ENGLISH-01`
-   `SCI-01`
-   `HIST-01`

The `QuestionIDIndex.txt` file lists the IDs, subjects, grade labels,
difficulty labels, and question text. When adding new questions, use
unique IDs and update the index so designers can find questions easily.

### Answer indexing

Each question has four answer choices. `correctAnswerIndex` is
**zero-based**:

-   `0` means the first choice (A).
-   `1` means the second choice (B).
-   `2` means the third choice (C).
-   `3` means the fourth choice (D).

The answer index must match the actual order of the `answers` array.
Incorrect indices cause the game to mark the wrong answer as correct.

## Question System Architecture

### `QuestionData.cs`

Defines the data model used for questions and the wrapper object used to
deserialize JSON.

Main types:

-   `QuestionSubject`: Mathematics, English, Science, and History.
-   `QuestionDifficulty`: Easy, Medium, and Hard.
-   `QuestionData`: one question and its metadata.
-   `QuestionDataCollection`: a top-level object containing a
    `questions` array.

`QuestionData` contains:

```text
  Field                  Purpose
  ---------------------- ----------------------------------------------------
  `id`                   Unique, stable identifier
  `subject`              Subject name stored in the dataset
  `gradeLevel`           Integer grade value from 0 to 12
  `gradeLabel`           Readable label such as `Kindergarten` or `Grade 6`
  `difficulty`           Starter difficulty label
  `question`             Question text
  `answers`              Ordered answer-choice array
  `correctAnswerIndex`   Zero-based index of the correct choice
```

The `QuestionDifficulty` enum is available for future typed difficulty
logic. In the current data model, the JSON difficulty is stored as a
string.

### `QuestionBank.cs`

`QuestionBank` is responsible for loading the subject files and
selecting questions. It exposes these primary methods:

-   `GetTargetGrade(int knowledgeAmount)`: calculates the target grade
    based on the configured Knowledge threshold.
-   `GetQuestionForSubject(QuestionSubject subject, int knowledgeAmount)`:
    selects a question from one subject at the target grade.
-   `GetRandomQuestion(int knowledgeAmount)`: selects a question across
    all loaded subjects at the target grade.
-   `GetSpecificQuestion(string questionId)`: finds a question by ID
    without applying adaptive grade selection.
-   `QuestionCount`: reports the number of questions loaded.

The component loads JSON through Unity `TextAsset` references and parses
it with `JsonUtility`. Each JSON file must contain an object with a
top-level `questions` array; a bare JSON array is not compatible with
this wrapper format.

### `QuestionPedestal.cs`

`QuestionPedestal` is an interactable station that chooses a question
and passes it to the question UI. It implements the project's
`IInteractable` interface, so it depends on the existing interaction
system.

The station supports three selection modes:

1.  **Fixed Subject** --- choose a random question from the configured
    subject at the player's target grade.
2.  **Random Subject** --- choose from any loaded subject at the
    player's target grade.
3.  **Specific Question** --- show the exact question ID configured in
    the Inspector. This mode intentionally bypasses adaptive grade
    selection.

The pedestal reads `GameManager.Instance.Knowledge` when interacted
with. After the UI reports the result, it calls
`GameManager.Instance.AddKnowledge(knowledgeReward)` when the answer is
correct and a `GameManager` exists.

### Existing integration dependencies

The starter scripts rely on project systems that are not included in the
databank package:

-   **`IInteractable`** --- provides `InteractionPrompt` and
    `Interact()`.
-   **`QuestionUI`** --- displays the question and answer options and
    invokes a result callback.
-   **`GameManager`** --- provides `Knowledge` and
    `AddKnowledge(int amount)`.
-   **Player interaction controller** --- detects nearby interactables
    and calls `Interact()` when the player presses the interaction key.

The `QuestionUI` should provide a method compatible with:

``` csharp
ShowQuestion(QuestionData question, System.Action<bool> onAnswered)
```

It should also expose an `IsOpen` property if the pedestal is to prevent
opening another question while one is already displayed. Match these
assumptions to the actual scripts in the Unity project before
integrating.

## Data Format and Adding Questions

### JSON schema

A dataset file must contain a top-level object with a `questions` array.
A question entry follows this structure:

``` json
{
  "questions": [
    {
      "id": "MATH-01",
      "subject": "Mathematics",
      "gradeLevel": 0,
      "gradeLabel": "Kindergarten",
      "difficulty": "Easy",
      "question": "How many sides does a triangle have?",
      "answers": ["2", "4", "3", "5"],
      "correctAnswerIndex": 2
    }
  ]
}
```

### Rules for adding questions

1.  **Use a unique ID.** Do not reuse an existing ID. Keep a consistent
    prefix for each subject. If needed, change IDs to make formatting simpler.
2.  **Use a supported subject name.** The subject values expected by the
    current bank are `Mathematics`, `English`, `Science`, and `History`.
3.  **Use a grade from 0 to 12.** `0` means Kindergarten.
4.  **Keep `gradeLabel` consistent with `gradeLevel`.**
5.  **Use four answer choices** unless the UI and data model are
    deliberately updated to support a different number.
6.  **Set `correctAnswerIndex` to the correct zero-based position.**
7.  **Use valid JSON.** Strings must use double quotes, and entries must
    be separated by commas.
8.  **Check educational accuracy.** Verify the question, answer choices,
    and answer key. Avoid ambiguous questions where more than one answer
    could reasonably be correct.
9.  **Review reading level and accessibility.** Keep language
    appropriate to the intended grade and avoid unnecessary cultural
    assumptions.

### Adding a new subject

Adding a fifth subject requires more than creating another JSON file.
The current implementation has a fixed `QuestionSubject` enum and four
serialized dataset fields in `QuestionBank`. To add a subject:

1.  Add the new value to `QuestionSubject`.
2.  Add a `TextAsset` field to `QuestionBank`.
3.  Load the new dataset in `Awake()`.
4.  Ensure the subject string in the JSON matches the expected subject
    name.
5.  Add or update the pedestal Inspector workflow.
6.  Add the file to the project and update this documentation.
7.  Test subject-specific and random selection.

A future refactor could replace the four fixed fields with a
configurable list of subject dataset entries.

## Progression and Rewards

### Current Knowledge-to-grade mapping

The starter setting is `knowledgePerGrade = 100` (subject to change). With that value:

```text
    Knowledge amount Target grade
  ------------------ --------------
               0--99 Kindergarten
            100--199 Grade 1
            200--299 Grade 2
            300--399 Grade 3
            400--499 Grade 4
            500--599 Grade 5
            600--699 Grade 6
            700--799 Grade 7
            800--899 Grade 8
            900--999 Grade 9
          1000--1099 Grade 10
          1100--1199 Grade 11
      1200 and above Grade 12
```

The calculation is clamped to the range 0--12. Change
`Knowledge Per Grade` in the Inspector to make progression faster or
slower.

### Selection behavior

When a question is requested, the bank:

1.  Calculates the target grade.
2.  Searches the chosen pool for questions at exactly that grade.
3.  If there are no exact matches, selects the nearest available lower
    grade.
4.  If no lower-grade question exists, selects the nearest higher grade.
5.  Chooses randomly from the questions at the selected grade.

This fallback helps when a subject does not yet have a question for
every grade. It does not guarantee that all subjects have equal
coverage.

### Knowledge versus currency

The starter system uses `GameManager.Knowledge` for both grade selection
and reward accumulation. If the same value is later spent on upgrades,
spending could lower the player's target grade. Before implementing
spendable shop currency, consider separating progression into distinct
values, for example:

-   **Knowledge XP:** permanent progression used to estimate a target
    learning level.
-   **Shards or Currency:** spendable resource used for purchases and
    upgrades.
-   **Subject Mastery:** optional per-subject progress based on
    performance in that subject.

This separation is a recommendation for future development, not part of
the current starter implementation.

## Multiplayer and Adaptive Difficulty

Multiplayer modes are part of the project direction, but the
question-databank starter scripts do not implement networking,
synchronization, matchmaking, or multiplayer authority.

When multiplayer is introduced, decide explicitly:

-   Whether each player receives a question at their own target grade or
    all players receive the same question.
-   Whether questions are selected by the server/host or locally by each
    client.
-   How the game prevents clients from inspecting correct answers before
    submitting a response.
-   How score, Knowledge, timers, and answer results are synchronized.
-   How to handle disconnections, duplicate submissions, and late
    responses.
-   Whether competitive rounds prioritize accuracy, speed, or a weighted
    combination.

### Future adaptive model

The current model maps a single Knowledge value to a grade band. A more
sophisticated system could consider:

-   Accuracy by subject and topic.
-   Recent correct and incorrect answers.
-   Time taken to answer.
-   Number of hints used.
-   Repeated exposure to the same question.
-   Confidence or mastery over time.
-   Accessibility and learning accommodations.

Do not treat the current grade mapping as a formal assessment or use it
to make educational placement decisions. It is a simple game-progression
mechanic and should be tested with actual players and reviewed for
fairness.

## User Interface and Accessibility

The intended question flow should present the question clearly, show
answer choices in a consistent order, provide feedback, and allow the
player to continue or close the panel.

Recommended UI behavior:

-   Display the subject and, if useful, the grade/difficulty metadata.
-   Disable answer buttons after a selection to prevent multiple
    submissions.
-   Clearly distinguish correct and incorrect feedback without relying
    on color alone.
-   Keep keyboard and controller navigation in mind.
-   Ensure the interaction prompt does not obscure the question or other
    critical HUD information.
-   Pause or suppress movement and combat input while the question panel
    is open, if that matches the intended gameplay.
-   Support adjustable text size and high-contrast presentation where
    practical.
-   Avoid placing essential question information only in audio or color.
-   Test at different screen resolutions and aspect ratios.

These are design recommendations. The exact UI behavior depends on the
project's current `QuestionUI` and input setup.

## Art Direction and World Building

The visual direction combines inviting surface environments with deeper,
more mysterious buried learning spaces. The desired style is a modular,
faceted, low-poly 3D world with flat shading and reusable assets
suitable for a beginner-friendly Unity workflow.

### Environment themes

-   **Surface ruins:** grass, forests, old stonework, paths, small
    settlements, and partially buried entrances.
-   **Mathematics --- Geometric Archive:** measured spaces, geometric
    forms, mechanisms, patterns, and structures that communicate
    proportion and spatial reasoning.
-   **History --- Hall of Ages:** records, monuments, artifacts,
    timelines, maps, and chambers reflecting different eras and
    societies.
-   **Science --- Alchemical Depths:** laboratories, natural specimens,
    elemental motifs, astronomical devices, and experimental spaces.
-   **English --- Scriptorium of Echoes:** inscriptions, books, stories,
    language puzzles, literary symbols, and spaces built around
    interpretation.
-   **The Synthesis:** a central, unfinished system connecting
    disciplines and representing the possibility of combining knowledge.

Subject areas should have distinct visual identities while sharing
modular architectural pieces so the world remains cohesive and
manageable to build.

## Testing and Troubleshooting

### Suggested test cases

```text
  -----------------------------------------------------------------------
  Area                    Test                    Expected behavior
  ----------------------- ----------------------- -----------------------
  Dataset loading         Assign all four valid   The bank loads 100
                          JSON files              questions

  Missing dataset         Leave one TextAsset     A warning is logged;
                          empty                   other datasets can
                                                  still load

  Invalid JSON            Provide malformed JSON  A parse/data error is
                                                  logged and the bad
                                                  dataset is not usable

  Exact grade             Request a subject with  A question at that
                          questions at the target grade is selected
                          grade                   

  Missing grade           Request a grade absent  The nearest lower grade
                          from a subject          is preferred; otherwise
                                                  the nearest higher
                                                  grade

  Specific ID             Request a valid ID      The exact question is
                                                  returned

  Invalid ID              Request a nonexistent   A warning is logged and
                          ID                      no question is returned

  Correct answer          Answer correctly at a   The configured reward
                          pedestal                is granted when a
                                                  GameManager exists

  Wrong answer            Answer incorrectly      No correct-answer
                                                  reward is granted

  Missing reference       Remove a required       A useful error or
                          reference               warning is logged

  Repeated play           Interact with the same  A question is selected
                          station several times   each time; repeats are
                                                  possible in the starter
                                                  version
  -----------------------------------------------------------------------
```

### Common issues (if encountered)

**No questions load** - Confirm all four TextAsset references are
assigned. - Confirm each JSON file has a top-level `questions` array. -
Check the Unity Console for parse errors. - Confirm there are no
trailing commas or invalid string quotes.

**A subject has no questions** - Confirm the JSON `subject` value
matches the subject name expected by `QuestionBank`. - Confirm the
correct file is assigned to the corresponding field. - Check whether the
dataset contains valid entries with IDs.

**The question panel does not open** - Confirm the `QuestionBank` exists
and is active. - Confirm the `QuestionUI` component is on an active
GameObject. - Confirm the pedestal has the correct references. - Confirm
the player's interaction system detects the pedestal and calls
`Interact()`. - Confirm the UI's `ShowQuestion` method accepts the
supplied data model.

**The wrong answer is marked correct** - Check `correctAnswerIndex`. -
Remember that indexing begins at zero. - Verify the correct answer
matches the exact order of the `answers` array.

**Question difficulty does not change** - Check the current Knowledge
value. - Check `Knowledge Per Grade`. - Confirm the requested subject
has questions for the expected grade. - Remember that specific-question
mode intentionally ignores adaptive grade selection.

**Duplicate class/compiler errors** - Make sure only one definition of
each class exists in the project. - Do not import a second copy of
`QuestionData`, `QuestionBank`, or `QuestionPedestal` under another
folder or namespace. - Ensure dependent scripts use the same class names
and method signatures.

## Known Limitations

The starter implementation is intentionally small and should be treated
as a foundation.

-   There are currently 100 questions: 25 per dataset.
-   The original fourth section is broader Social Studies content,
    including history, geography, government, civics, and economics; it
    is stored under `History`.
-   Difficulty is assigned by broad grade bands and has not been
    formally calibrated.
-   The bank selects randomly among eligible questions but does not
    track which questions have already been asked.
-   Repeated questions are therefore possible, including in repeated
    visits to a pedestal.
-   There is no built-in topic-level mastery tracking.
-   There is no built-in question timer, hint system, explanation field,
    or retry policy in the data schema.
-   The question bank does not implement networking or secure
    multiplayer answer handling.
-   Correct-answer indices and content should be reviewed before
    release.
-   Adaptive grade is based on a single Knowledge value rather than
    demonstrated mastery.
-   The scripts depend on project classes (`IInteractable`,
    `QuestionUI`, `GameManager`) that are not bundled with the databank
    starter package.
-   The system does not currently validate every field in every question
    entry.

## Development Roadmap

**The following roadmap is a suggested sequence, not a statement that these features are already implemented.**

### Phase 1 --- Stabilize the question foundation

-   Import the starter files into the Unity project.
-   Verify all 100 questions and correct-answer indices.
-   Add automated/editor validation for duplicate IDs, invalid grades,
    missing answers, and out-of-range correct indices.
-   Test every selection mode.
-   Confirm that Knowledge rewards work with the current `GameManager`.

### Phase 2 --- Improve question content and selection

-   Expand the question pool for every subject and grade.
-   Add topic tags such as fractions, grammar, ecology, and civics.
-   Track questions already asked during a session.
-   Add optional explanations and hints.
-   Review difficulty per question rather than using only grade bands.
-   Add a content-authoring workflow and update the ID index
    automatically.

### Phase 3 --- Separate progression systems

-   Separate permanent Knowledge XP from spendable currency.
-   Track subject-specific mastery.
-   Reward consistency and improvement, not only speed.
-   Tune progression thresholds using playtests.

### Phase 4 --- Integrate world interactions

-   Add subject-themed pedestals and stations to environments.
-   Connect stations to tasks, puzzles, and environmental interactions.
-   Make question panels reliably pause or suppress conflicting gameplay
    input.
-   Add clear feedback and accessible UI navigation.

### Phase 5 --- Multiplayer and competitive modes

-   Choose a networking architecture.
-   Determine authority for question selection, answer validation, and
    score updates.
-   Synchronize timers, rewards, and round state.
-   Test fairness across players with different progression levels.
-   Add leaderboards or round summaries where appropriate.

### Phase 6 --- Build the wider Archive experience

-   Develop the Geometric Archive, Hall of Ages, Alchemical Depths, and
    Scriptorium of Echoes.
-   Build the central Synthesis area.
-   Add exploration goals, trials, progression rewards, and narrative
    discovery.
-   Conduct educational, usability, and multiplayer playtests.

## Contributing and Version Control

When working on the project:

-   Make focused changes and commit related files together.
-   Keep question IDs stable after publication; if a question is
    removed, document the change rather than silently reusing its ID.
-   Review JSON diffs carefully because a misplaced comma or changed
    answer order can break a question.
-   Test changes in Unity after modifying data models or selection
    logic.
-   Avoid committing generated build output, temporary files, IDE
    caches, or local-only settings.
-   Do not commit secrets, private credentials, or service tokens.
-   Use branches for substantial features and review changes before
    merging.
-   Record any changes to the JSON schema in this README and the
    databank documentation.

A suitable commit message describes the change directly, for example:

``` text
Add Grade 6 science questions
Prevent duplicate question IDs
Improve pedestal question selection
```
