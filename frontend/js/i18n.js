// i18n.js -- English translation system
// Uses data-i18n attributes on HTML elements for automatic text swapping.

var translations = Object.freeze({
  en: Object.freeze({
    // Hero
    'hero.headline': 'One route for the whole group',
    'hero.sentence': 'Pick a destination, swipe the cards, and AI builds your day-by-day plan.',
    'hero.cta': 'Plan a trip',
    'hero.link.how': 'How it works',
    'hero.link.features': 'Features',
    'hero.link.team': 'Team',
    'hero.join.placeholder': 'Enter team code',
    'hero.join.btn': 'Join',
    'hero.join.empty': 'Please enter a team code.',

    // Demo card
    'demo.desc': 'Legendary fire-breathing dragon sculpture at the foot of Wawel Hill.',
    'demo.hint': 'swipe the card left or right',
    'demo.added': 'Added to your route!',
    'demo.removed': 'Skipped',

    // How it works
    'howit.heading': 'Your trip, printed',
    'howit.paragraph': 'From idea to finished plan in minutes. Pick a direction, and the rest happens on its own.',
    'howit.arrival': 'Arrival',
    'howit.choose': 'Choose your destination',
    'howit.explore': 'AI explores the area',
    'howit.midday': 'Midday',
    'howit.swipe': 'Group swipes on cards',
    'howit.tally': 'Votes tallied',
    'howit.departure': 'Departure',
    'howit.build': 'AI builds the route',
    'howit.instant': 'instant',
    'howit.final': 'One route, aligned',

    // Features
    'features.heading': 'What AlignRoute does',
    'features.ai.name': 'AI Explorer',
    'features.ai.desc': 'AI finds what is worth seeing',
    'features.voting.name': 'Group Voting',
    'features.voting.desc': 'One swipe per friend',
    'features.route.name': 'Smart Route',
    'features.route.desc': 'Distance-optimized days',

    // Team letter
    'letter.heading': 'From the team',
    'letter.p1': 'AlignRoute started after a trip to Barcelona that almost did not happen. Five people, five different ideas for every day. Half the group wanted the beach, the rest wanted museums.',
    'letter.p2': 'We spent more time arguing than sightseeing. When we got back, we thought - there has to be a better way.',
    'letter.p3': 'We started with a simple question: what if everyone could vote on the attractions they care about, and an algorithm would build a sensible route from those votes?',
    'letter.p4': 'That is how AlignRoute was born. An app that turns the chaos of group planning into one aligned travel plan.',
    'letter.p5': 'We hope your trips go smoother than our first one.',
    'letter.sign': '- The AlignRoute Team',

    // CTA
    'cta.text': 'Plan your next trip together',
    'cta.link': 'Start now',

    // Footer
    'footer.statement': 'AlignRoute connects travelers into one route',
    'footer.project': 'Academic project - 2026',
    'footer.trip': 'Plan a trip',

    // SPA screens - Create
    'create.title': 'New Session',
    'create.destination': 'Destination',
    'create.destination.placeholder': 'e.g. Krakow, Barcelona...',
    'create.duration': 'Trip duration',
    'create.duration.days': 'days',
    'create.duration.day': 'day',
    'create.nickname': 'Your nickname',
    'create.nickname.placeholder': 'e.g. John',
    'create.language': 'Language',
    'create.submit': 'Create session',
    'create.back': 'Back',

    // SPA screens - Join
    'join.title': 'Join Session',
    'join.destination': 'Destination',
    'join.duration': 'Duration',
    'join.organizer': 'Organizer',
    'join.nickname': 'Your nickname',
    'join.nickname.placeholder': 'e.g. John',
    'join.submit': 'Join',
    'join.loading': 'Loading session...',
    'join.error': 'Session not found.',
    'join.days': 'days',

    // SPA screens - Lobby
    'lobby.title': 'Waiting Room',
    'lobby.code': 'Session code',
    'lobby.copy': 'Copy',
    'lobby.copied': 'Copied!',
    'lobby.share': 'Share link',
    'lobby.participants': 'Participants',
    'lobby.start': 'Start exploration',
    'lobby.waiting': 'Waiting for organizer...',
    'lobby.you': '(You)',

    // SPA screens - Voting
    'voting.title': 'Voting',
    'voting.progress': '{current}/{total} cards',
    'voting.exclude': 'Exclude categories',
    'voting.participants': 'Participants',
    'voting.done': 'Done voting',
    'voting.end': 'End voting',
    'voting.cards.of': 'of',
    'voting.no.cards': 'No cards to vote on',
    'voting.waiting': 'Waiting for results...',
    'voting.voted': 'voted',

    // SPA screens - Results
    'results.title': 'Results & Itinerary',
    'results.summary': 'Voting Summary',
    'results.yes': 'Yes',
    'results.no': 'No',
    'results.itinerary': 'Day-by-Day Plan',
    'results.day': 'Day',
    'results.map': 'Map',
    'results.share': 'Share plan',
    'results.copy': 'Copy plan as text',
    'results.copied': 'Copied!',
    'results.generating': 'Generating plan...',
    'results.duration': 'Duration',
    'results.minutes': 'min',

    // Navigation
    'nav.language': 'EN',
    'nav.home': 'Home',
    'nav.new': 'New session',

    // Errors
    'error.generic': 'An error occurred. Please try again.',
    'error.network': 'Could not connect to server.',
    'error.session.not.found': 'Session not found.',
  }),
});

/**
 * Get a translated string by key, with optional parameter replacement.
 * @param {string} key - The translation key
 * @param {string} lang - Language code
 * @param {Object} [params] - Key-value pairs for placeholder replacement
 * @returns {string} The translated string
 */
function t(key, lang, params) {
  var langDict = translations[lang] || translations.en;
  var text = langDict[key] || translations.en[key] || key;

  if (params) {
    Object.keys(params).forEach(function (paramKey) {
      text = text.replace(new RegExp('\\{' + paramKey + '\\}', 'g'), params[paramKey]);
    });
  }

  return text;
}

/**
 * Apply translations to all elements with data-i18n attributes.
 * @param {string} lang - Language code
 */
function applyTranslations(lang) {
  var elements = document.querySelectorAll('[data-i18n]');
  elements.forEach(function (el) {
    var key = el.getAttribute('data-i18n');
    el.textContent = t(key, lang);
  });

  var placeholders = document.querySelectorAll('[data-i18n-placeholder]');
  placeholders.forEach(function (el) {
    var key = el.getAttribute('data-i18n-placeholder');
    el.placeholder = t(key, lang);
  });

  var ariaLabels = document.querySelectorAll('[data-i18n-aria]');
  ariaLabels.forEach(function (el) {
    var key = el.getAttribute('data-i18n-aria');
    el.setAttribute('aria-label', t(key, lang));
  });

  document.documentElement.lang = 'en';
}

// Exports for use in app.js
window.i18n = Object.freeze({ t: t, applyTranslations: applyTranslations, translations: translations });