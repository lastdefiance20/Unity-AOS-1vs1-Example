# Ezreal Unity Project with Python Control

## Visual Demo
![Ezreal AI Demo](Assets/Demo/demo.mp4)

This Unity project features an Ezreal-like character (from League of Legends) with abilities (Q, F, G) and an enemy AI. It includes a TCP/UDP interface for external control via Python, allowing for automated testing or AI agent integration.

## Features

-   **Character Controller**: Click-to-move, Q (Fireball), F (Teleport), G (Dance).
-   **Enemy AI**: Kiting, Strafing, Predictive Aiming, and Health Bar.
-   **Remote Control**:
    -   **Screen Streaming**: 4 FPS video stream via TCP (Port 5001).
    -   **Input Injection**: Control character movement via TCP commands from Python.
    -   **Remote Restart**: Restart the game via UDP (Port 5000).

## Setup & Run

### Prerequisites
-   Unity 2022.3 or later (Universal Render Pipeline recommended).
-   Python 3.x (for running `Test.py`).

### Running in Editor
1.  Open the project in Unity.
2.  Open the `BaseScene` (or your main scene).
3.  Ensure `GameManager` and an object with `ScreenStreamer` script exist in the scene.
4.  Press **Play**.

### Building the Project
1.  Go to **File > Build Settings**.
2.  Add your Open Scene to "Scenes In Build".
3.  Select **PC, Mac & Linux Standalone**.
4.  Click **Build** and choose a folder (e.g., `Builds/`).
5.  Run the generated executable (app).

## Using Python Control (`Test.py`)

The `Test.py` script connects to the running game (Editor or Build) and performs the following:
1.  Receives game frames (screenshots) via TCP.
2.  Saves frames to a `temp_frame` folder.
3.  Sends random movement commands (Right-Click equivalent) to the game.

### Usage
1.  Start the Game (Editor or Build).
2.  Open a terminal in the project root.
3.  Run the script:
    ```bash
    python3 Test.py
    ```
4.  You should see:
    -   "Connected to 127.0.0.1:5001"
    -   Frames being saved to `temp_frame/`.
    -   "Sent Move to ..." logs.
    -   The character in the game moving to random corners.

## Architecture

-   **Unity**:
    -   `ScreenStreamer.cs`: Captures screen at 4FPS, sends JPG via TCP, receives Move commands.
    -   `GameManager.cs`: Handles UDP restart signals.
    -   `PlayerController.cs`: Handles movement and abilities.
-   **Python**:
    -   `Test.py`: TCP Client for video/control.
