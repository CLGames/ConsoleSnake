using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Schema;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Timers;

namespace Game_V2_Project
{
    internal class Program
    {

        // Generally y goes before x in the coordinates apart from when setting the scale for the display size and setting start position

        // Display values:
        // 0 = empty space
        // 1 = Snake stripe (blue)
        // 2 = Food (red)
        // 3 = Snake stripe (Dark blue)
        // 4 = Snake head (cyan)

        static void Main(string[] args)
        {
            Game game = new Game(120);
            while (true)
            {
                game.Setup();
                game.Play();
            }
        }

    }

    // Controls all the classes and the game
    public class Game
    {
        private int tickSpeed;
        private int score;
        private int recordScore;
        private Display display;
        private bool game;
        private Food food;
        private Snake snake;
        private Stopwatch stopwatch;
        private int temp;

        public Game(int tickSpeed)
        {
            this.tickSpeed = tickSpeed;
        }

        public void Setup()
        {
            Console.Clear();
            score = 0;
            recordScore = int.Parse(File.ReadAllText("recordScore.txt"));
            display = new Display(20, 20); // x, y
            display.Initialise();

            game = true;

            food = new Food(ref display);
            snake = new Snake(4, 'W', ref food, ref display);

            stopwatch = new Stopwatch();
            stopwatch.Start();
        }

        public void Play()
        {
            while (game)
            {
                temp = snake.GetLength();
                TimeSpan time = stopwatch.Elapsed;
                display.Print(score, recordScore, time);
                Thread.Sleep(tickSpeed);
                game = snake.Move();
                if (temp != snake.GetLength())
                {
                    score++;
                    if (score > recordScore)
                    {
                        recordScore = score;
                        File.WriteAllText("recordScore.txt", recordScore.ToString());
                    }
                }

            }

            stopwatch.Stop();
            Console.SetCursorPosition(0, display.GetY() + 1);
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Game Over. Press any key to play again.");
            Console.ReadKey();
        }
    }
    // Defines the basic behaviour and attributes of the food and snake entities in the game
    public abstract class Entity
    {
        protected int x;
        protected int y;
        protected int character;
        protected Display display;

        public Entity(int x, int y, int character, ref Display display)
        {
            this.x = x;
            this.y = y;
            this.character = character;
            this.display = display;
        }

        // Return the character used to represent the entity in the 2D array
        public int GetCharacter()
        {
            return character;
        }

        // Accesses the display class to update a value in the 2D array at the given index. Optional erase the previous position on the display.
        public void UpdatePosition(int newY, int newX, bool erase, int eraseY, int eraseX, int c, bool update)
        {
            display.Update(newY, newX, c);

            if (erase)
            {
                display.Update(eraseY, eraseX, 0);
            }
            
            if (update)
            {
                y = newY;
                x = newX;
            }
        }
    }

    // Snake class. All the behaviour specific to the snake
    public class Snake : Entity
    {
        private int length;
        private char direction;
        private List<int> xBuffer = new List<int>();
        private List<int> yBuffer = new List<int>();
        private List<int> cBuffer = new List<int>();
        private int c;
        private Food food;
        public Snake(int length, char direction, ref Food food, ref Display display) : base (0, 0, 1, ref display)
        {
            this.length = length;
            this.direction = direction;
            int startX = display.GetX() / 2 - 1;
            int startY = display.GetY() / 2 - 1;
            this.food = food;
            c = 0;
            UpdatePosition(startY, startX, false, 0, 0, character, true);
        }

        // Return length of snake
        public int GetLength()
        {
            return length;
        }

        // Moves the snake forwards in its current direction. Wraps around the board if at the edge.
        public bool Move()
        {
            bool game = true;
            ChangeDirection();
            int newX = x;
            int newY = y;
            int maxX = display.GetX();
            int maxY = display.GetY();
            switch (direction)
            {
                case 'N':
                    newY--;
                    break;
                case 'S':
                    newY++;
                    break;
                case 'E':
                    newX++;
                    break;
                case 'W':
                    newX--;
                    break;
            }

            if (newY >= maxY) newY = 0;
            else if (newX >= maxX) newX = 0;
            else if (newY < 0) newY = maxY - 1;
            else if (newX < 0) newX = maxX - 1;

            xBuffer.Add(x);
            yBuffer.Add(y);
            if (c == 0)
            {
                c = 1;
            }
            else c = 0;
            cBuffer.Add(c);

            game = CheckMove(newY, newX);
            if (!game) return false;

            UpdatePosition (newY, newX, false, 0, 0, 4, true);

            if (xBuffer.Count >= length)
            {
                UpdatePosition(y, x, true, yBuffer[0], xBuffer[0], 4, true);
                xBuffer.RemoveAt(0);
                yBuffer.RemoveAt(0);
            }

            for (int i = 0; i < xBuffer.Count; i++)
            {
                int check = 0;
                if (length % 2 == 0) check = 1;
                if (cBuffer[i] == check)
                {
                    UpdatePosition(yBuffer[i], xBuffer[i], false, 0, 0, 3, false);
                }
                else
                {
                    UpdatePosition(yBuffer[i], xBuffer[i], false, 0, 0, character, false);
                }
                
            }

            return true;
        }

        // Change direction the snake travels in with the key input
        public void ChangeDirection()
        {
            if (Console.KeyAvailable)
            {
                ConsoleKey key = ConsoleKey.X;
                while (Console.KeyAvailable)
                {
                    key = Console.ReadKey(true).Key;
                }

                switch (key)
                {
                    case ConsoleKey.UpArrow:
                        if (direction != 'S') direction = 'N';
                        break;
                    case ConsoleKey.DownArrow:
                        if (direction != 'N') direction = 'S';
                        break;
                    case ConsoleKey.RightArrow:
                        if (direction != 'W') direction = 'E';
                        break;
                    case ConsoleKey.LeftArrow:
                        if (direction != 'E') direction = 'W';
                        break;
                }

            }
            
        }

        // Check if the next move will consume food or bump into self
        private bool CheckMove(int checkY, int checkX)
        {
            int value = display.GetValue(checkY, checkX);
            if (value == character || value == 3 || value == 4)
            {
                return false;
            }
            else if (value == food.GetCharacter())
            {
                food.Move();
                length++;
            }
            return true;
        }
    }

    // Food class. All the behaviour specific to the food.
    public class Food : Entity
    {
        private Random random = new Random();
        public Food(ref Display display) : base (0, 0, 2, ref display)
        {
            Move();
        }
        public bool Move()
        {
            int yL = display.GetY();
            int xL = display.GetX();
            int[,] spaces = new int[yL*xL, 2];
            int index = 0;
            int randomIndex = 0;
            // check all positions on display and look for empty spaces. Then choose a random empty space to place the food. If no empty space then the game is over
            for (int yCount = 0; yCount < yL; yCount++)
            {
                for (int xCount = 0; xCount < xL; xCount++)
                {
                    if (display.GetValue(yCount, xCount) == 0)
                    {
                        spaces[index, 0] = yCount;
                        spaces[index, 1] = xCount;
                        index++;
                    }
                    
                }
            }
            if (index == 0) return false;
            randomIndex = random.Next(0, index + 1);
            UpdatePosition(spaces[randomIndex, 0], spaces[randomIndex, 1], true, y, x, character, true);
            return true;
        }
    }

    // Display class. Handles the 2D array for the display and anything to do with the console
    public class Display
    {
        private int[,] display;
        private int xL;
        private int yL;
        public Display(int x, int y)
        {
            display = new int[y, x];
            xL = x;
            yL = y;
        }

        // Prints out the whole game display as well as the scores and time
        public void Print(int score, int recordScore, TimeSpan time)
        {
            Console.CursorVisible = false;
            Console.SetCursorPosition(0, 0);
            for (int y = 0; y < yL ; y++)
            {
                for (int x = 0; x < xL; x++)
                {
                    switch (display[y, x])
                    {
                        case 0:
                            Console.ForegroundColor = ConsoleColor.DarkGray;
                            break;
                        case 1:
                            Console.ForegroundColor = ConsoleColor.Blue;
                            break;
                        case 2:
                            Console.ForegroundColor = ConsoleColor.Red;
                            break;
                        case 3:
                            Console.ForegroundColor = ConsoleColor.DarkBlue;
                            break;
                        case 4:
                            Console.ForegroundColor = ConsoleColor.Cyan;
                            break;
                        default:
                            Console.ForegroundColor = ConsoleColor.Black;
                            break;
                    }
                    Console.Write("██");
                }
                Console.WriteLine();
            }

            Console.ForegroundColor = ConsoleColor.Gray;
            Console.SetCursorPosition(xL * 2 + 17, 4);
            Console.Write(convertScore(score.ToString()));
            Console.SetCursorPosition(xL * 2 + 17, 5);
            Console.ForegroundColor= ConsoleColor.Yellow;
            Console.Write(convertScore(recordScore.ToString()));
            Console.SetCursorPosition(xL * 2 + 8, 7);
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.Write(convertScore(time.ToString(@"mm\:ss\.f")));

        }

        // Converts the score to a string format with zeros to fill in the space - for consistent display size
        private string convertScore(string num)
        {
            string temp = "";
            for (int i = 0; i < 3 - num.Length; i++)
            {
                temp += '0';
            }

            return temp + num;
        }

        // Sets all the values in the 2D array and prints the text that will not be modified throughout the game
        public void Initialise()
        {
            Console.ForegroundColor = ConsoleColor.White;
            for (int y = 0; y < yL; y++)
            {
                for (int x = 0; x < xL; x++)
                {
                    display[y, x] = 0;
                }
                Console.SetCursorPosition(xL * 2 + 30, y);
                Console.Write('|');
                Console.WriteLine();
            }
            for (int y = 0;y < 3; y++)
            {
                Console.SetCursorPosition(xL * 2 + 30, yL + y);
                Console.Write('|');
            }
            Console.SetCursorPosition (0, yL + 2);
            for (int x = 0;x < xL * 2 + 30; x++)
            {
                Console.Write('_');
            }
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.SetCursorPosition(xL * 2 + 2, 0);
            Console.Write("SNAKE");
            Console.SetCursorPosition(xL * 2 + 2, 2);
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write("Use the arrow keys to play");
            Console.SetCursorPosition(xL * 2 + 2, 4);
            Console.Write("Current Score: ");
            Console.SetCursorPosition(xL * 2 + 2, 5);
            Console.Write("Record Score: ");
            Console.SetCursorPosition(xL * 2 + 2, 7);
            Console.Write("Time: ");
        }

        // Returns the width of the 2D array
        public int GetX()
        {
            return xL;
        }

        // Returns the height of the 2D array
        public int GetY()
        {
            return yL;
        }

        // Returns the value in the 2D array at a given index
        public int GetValue(int y, int x)
        {
            return display[y, x];
        }
        // Updates the value in the 2D array at a given index with a given value
        public void Update(int y, int x, int value)
        {
            display[y, x] = value;
        }
    }
}
