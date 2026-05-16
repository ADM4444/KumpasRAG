// wwwroot/js/chatbot.js
(function () {
  'use strict';

  let isOpen    = false;
  let isLoading = false;
  const history = [];

  // ── Toggle drawer ──────────────────────────────────────────
  window.toggleChatbot = function () {
    isOpen = !isOpen;
    const drawer = document.getElementById('chatbotDrawer');
    drawer.classList.toggle('open', isOpen);
    if (isOpen) {
      setTimeout(() => document.getElementById('chatbotInput')?.focus(), 300);
    }
  };

  // ── Send message ──────────────────────────────────────────
  window.sendChatbotMessage = async function () {
    if (isLoading) return;
    const input    = document.getElementById('chatbotInput');
    const question = input.value.trim();
    if (!question) return;

    input.value = '';
    appendMessage('user', question);
    history.push({ role: 'user', content: question });

    const typingEl = showTyping();
    isLoading = true;

    try {
      const response = await fetch('/Chatbot/Ask', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'RequestVerificationToken': getAntiForgeryToken(),
        },
        body: JSON.stringify({ question, history: history.slice(-10) }),
      });

      typingEl.remove();

      if (!response.ok) {
        appendMessage('bot', 'The magic seems disrupted. Please try again.');
        return;
      }

      const data   = await response.json();
      const answer = data.answer ?? 'The Oracle is silent...';
      appendMessage('bot', answer);
      history.push({ role: 'assistant', content: answer });

      // Keep history from growing too large
      if (history.length > 20) history.splice(0, 2);

    } catch (err) {
      typingEl.remove();
      appendMessage('bot', 'A connection to the wizarding world failed. Try again.');
    } finally {
      isLoading = false;
    }
  };

  function appendMessage(role, text) {
    const container = document.getElementById('chatbotMessages');
    const div       = document.createElement('div');
    div.className   = role === 'bot' ? 'bot-msg' : 'user-msg';
    // Safely set text (no XSS)
    div.textContent = text;
    container.appendChild(div);
    container.scrollTop = container.scrollHeight;
  }

  function showTyping() {
    const container = document.getElementById('chatbotMessages');
    const div       = document.createElement('div');
    div.className   = 'bot-typing';
    div.innerHTML   = `
      <span class="typing-dot"></span>
      <span class="typing-dot"></span>
      <span class="typing-dot"></span>
    `;
    container.appendChild(div);
    container.scrollTop = container.scrollHeight;
    return div;
  }

  function getAntiForgeryToken() {
    const el = document.querySelector('input[name="__RequestVerificationToken"]');
    return el ? el.value : '';
  }

  // Close on Escape
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && isOpen) toggleChatbot();
  });

})();
