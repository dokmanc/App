# Explanation of `passive: true`

A passive event listener tells the browser:

“I promise I will NOT call event.preventDefault() inside this handler.”

Why does that matter?

Because if the browser knows you won’t block scrolling, it can make scrolling smoother and faster, especially on mobile.

🚀 Why passive: true is useful for scroll events
Normally, when you scroll, the browser pauses briefly to check:

“Does the event handler want to cancel this scroll?”

If you mark the listener as passive, the browser doesn’t need to wait.
It can scroll immediately and run your handler asynchronously.

This improves performance and reduces scroll jank.

🧩 Example of a passive scroll handler
js
container.addEventListener("scroll", () => {
  console.log("scrolling...");
}, { passive: true });
This handler cannot call event.preventDefault().
If it tries, the browser will ignore it.