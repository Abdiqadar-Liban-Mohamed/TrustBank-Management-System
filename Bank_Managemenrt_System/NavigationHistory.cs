using System;

using System.Collections.Generic;



namespace Bank_Managemenrt_System

{

    /// <summary>Tracks in-app page visits so Back/Forward return to prior pages.</summary>

    public class NavigationHistory

    {

        private readonly Stack<string> _back = new Stack<string>();

        private readonly Stack<string> _forward = new Stack<string>();

        private bool _suppressRecording;



        public bool CanGoBack => _back.Count > 0;



        public bool CanGoForward => _forward.Count > 0;



        public string PeekBackTarget()

        {

            return _back.Count > 0 ? _back.Peek() : null;

        }



        public string PeekForwardTarget()

        {

            return _forward.Count > 0 ? _forward.Peek() : null;

        }



        public void Record(string fromView, string toView)

        {

            if (_suppressRecording) return;

            if (string.IsNullOrWhiteSpace(fromView) || string.IsNullOrWhiteSpace(toView)) return;

            if (string.Equals(fromView, toView, StringComparison.OrdinalIgnoreCase)) return;

            _back.Push(fromView);

            _forward.Clear();

        }



        public string GoBack(string currentView)

        {

            if (_back.Count == 0) return null;

            _suppressRecording = true;

            var target = _back.Pop();

            if (!string.IsNullOrWhiteSpace(currentView))

                _forward.Push(currentView);

            return target;

        }



        public string GoForward(string currentView)

        {

            if (_forward.Count == 0) return null;

            _suppressRecording = true;

            var target = _forward.Pop();

            if (!string.IsNullOrWhiteSpace(currentView))

                _back.Push(currentView);

            return target;

        }



        public void EndNavigation()

        {

            _suppressRecording = false;

        }



        public void Clear()

        {

            _back.Clear();

            _forward.Clear();

            _suppressRecording = false;

        }

    }

}

