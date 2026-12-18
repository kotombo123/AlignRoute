// results.js -- Results/itinerary screen: summary, timeline, map, sharing

var votesSummaryState = {
  sessionId: null,
  data: null,
};

/**
 * Resolve English UI text from i18n with a safe ASCII fallback.
 * @param {string} key
 * @param {string} fallback
 * @returns {string}
 */
function trEn(key, fallback) {
  if (window.i18n && typeof window.i18n.t === 'function') {
    var val = window.i18n.t(key, 'en');
    if (val && val !== key) return val;
  }
  return fallback;
}

/**
 * Convert backend itinerary format to the internal format used by renderTimeline/renderResultsMap.
 * Backend returns: {plan: [{day, date, attractions: [{id, name, suggestedTime, durationMinutes, notes}]}]}
 * Internal format: {days: [{dayNumber, attractions: [{id, name, time, duration, lat, lon, notes}]}]}
 */
function normalizeItinerary(data) {
  if (!data) return null;
  if (data.days) return data; // already MOCK_ITINERARY format

  var rawDays = data.plan || [];

  if (data.planJson && typeof data.planJson === 'string') {
    try {
      var cleanString = data.planJson.replace(/```json/gi, '').replace(/```/g, '').trim();
      var parsed = JSON.parse(cleanString);
      rawDays = parsed.plan || [];
    } catch (err) {
      console.error('Failed to parse generated plan:', err);
    }
  }

  var coordMap = {};
  state.attractions.forEach(function (a) {
    coordMap[String(a.id)] = { lat: a.lat || 0, lon: a.lon || 0 };
  });

  var days = rawDays.map(function (day) {
    var attrs = (day.attractions || []).map(function (attr) {
      var coords = coordMap[String(attr.id)] || {};
      return {
        id: attr.id,
        name: attr.name || '',
        time: attr.suggestedTime || attr.time || '',
        duration: attr.durationMinutes || attr.duration || 0,
        notes: attr.notes || '',
        lat: coords.lat || 0,
        lon: coords.lon || 0,
      };
    });
    return {
      dayNumber: day.day || day.dayNumber || 1,
      attractions: attrs,
    };
  });

  return { days: days };
}

/**
 * Load aggregated group votes from the backend and re-render the summary grid.
 * @returns {Promise<Object|null>}
 */
function loadVotesSummary() {
  var requestedSessionId = state.sessionId;
  if (!requestedSessionId || !window.api || typeof window.api.getVotesSummary !== 'function') {
    return Promise.resolve(null);
  }

  return window.api.getVotesSummary(requestedSessionId)
    .then(function (summary) {
      if (state.sessionId !== requestedSessionId) return null;
      votesSummaryState.sessionId = requestedSessionId;
      votesSummaryState.data = summary;
      renderVoteSummary();
      return summary;
    })
    .catch(function (err) {
      console.error('Failed to load group votes summary:', err);
      return null;
    });
}

/**
 * Public helper to refresh group votes when a SignalR VoteUpdate arrives.
 */
function refreshGroupVotesSummary() {
  if (!document.getElementById('results-vote-grid')) return;
  loadVotesSummary();
}

/**
 * Navigate to results screen and load itinerary + group votes summary.
 */
function showResults() {
  navigateTo('results');

  if (votesSummaryState.sessionId !== state.sessionId) {
    votesSummaryState.sessionId = state.sessionId;
    votesSummaryState.data = null;
  }

  renderVoteSummary();
  loadVotesSummary();

  window.api.getItinerary(state.sessionId)
    .then(function (data) {
      updateState({ itinerary: normalizeItinerary(data) });
      renderResults();
    })
    .catch(function () {
      updateState({ itinerary: MOCK_ITINERARY });
      renderResults();
    });
}

/**
 * Render all results sub-panels.
 */
function renderResults() {
  renderVoteSummary();
  renderTimeline();
  renderResultsMap();
  bindShareButton();
}

/**
 * Render the vote summary grid showing aggregated group Yes / No counts.
 * Falls back to local state.votes until the backend summary loads.
 */
function renderVoteSummary() {
  var grid = document.getElementById('results-vote-grid');
  if (!grid) return;

  grid.innerHTML = '';

  var hasGroupSummary =
    votesSummaryState.sessionId === state.sessionId &&
    votesSummaryState.data &&
    Array.isArray(votesSummaryState.data.attractions);

  if (hasGroupSummary) {
    var items = votesSummaryState.data.attractions;

    if (items.length === 0) {
      var emptyCard = document.createElement('div');
      emptyCard.className = 'vote-result-card';
      emptyCard.textContent = 'No attractions in this session yet.';
      grid.appendChild(emptyCard);
      return;
    }

    items.forEach(function (item) {
      var card = document.createElement('div');
      card.className = 'vote-result-card';
      card.setAttribute('data-attraction-id', String(item.attractionId));

      var info = document.createElement('div');
      var nameEl = document.createElement('div');
      nameEl.style.fontWeight = '600';
      nameEl.style.marginBottom = '4px';
      nameEl.textContent = item.name || 'Unnamed attraction';

      var votesEl = document.createElement('div');
      votesEl.className = 'vote-result-card__votes';

      var yesSpan = document.createElement('span');
      yesSpan.className = 'vote-result-card__yes';
      yesSpan.textContent = item.yesCount + ' Yes';

      var sep = document.createTextNode(' \u00B7 ');

      var noSpan = document.createElement('span');
      noSpan.className = 'vote-result-card__no';
      noSpan.textContent = item.noCount + ' No';

      votesEl.appendChild(yesSpan);
      votesEl.appendChild(sep);
      votesEl.appendChild(noSpan);

      info.appendChild(nameEl);
      info.appendChild(votesEl);
      card.appendChild(info);
      grid.appendChild(card);
    });
    return;
  }

  // Fallback: local votes while group summary is loading or unavailable
  state.attractions.forEach(function (a) {
    var voted = state.votes[a.id];
    var card = document.createElement('div');
    card.className = 'vote-result-card';

    var info = document.createElement('div');
    var nameEl = document.createElement('div');
    nameEl.style.fontWeight = '600';
    nameEl.style.marginBottom = '4px';
    nameEl.textContent = a.name;

    var votesEl = document.createElement('div');
    votesEl.className = 'vote-result-card__votes';

    if (voted === true) {
      var yesOnly = document.createElement('span');
      yesOnly.className = 'vote-result-card__yes';
      yesOnly.textContent = 'Yes';
      votesEl.appendChild(yesOnly);
    } else if (voted === false) {
      var noOnly = document.createElement('span');
      noOnly.className = 'vote-result-card__no';
      noOnly.textContent = 'No';
      votesEl.appendChild(noOnly);
    } else {
      var noneSpan = document.createElement('span');
      noneSpan.style.color = 'var(--muted)';
      noneSpan.textContent = '-';
      votesEl.appendChild(noneSpan);
    }

    info.appendChild(nameEl);
    info.appendChild(votesEl);
    card.appendChild(info);
    grid.appendChild(card);
  });
}

/**
 * Render the day-by-day timeline from the itinerary.
 */
function renderTimeline() {
  var container = document.getElementById('results-timeline');
  if (!container || !state.itinerary) return;

  container.innerHTML = '';

  state.itinerary.days.forEach(function (day, idx) {
    var daySection = document.createElement('div');
    daySection.className = 'timeline__day animate-fade-in-up';
    daySection.style.animationDelay = (idx * 120) + 'ms';

    var header = document.createElement('div');
    header.className = 'timeline__day-header';

    var badge = document.createElement('div');
    badge.className = 'timeline__day-badge';
    badge.style.background = window.mapUtils.getDayColor(idx);
    badge.textContent = day.dayNumber;

    var label = document.createElement('div');
    label.className = 'timeline__day-label';
    label.textContent = trEn('results.day', 'Day') + ' ' + day.dayNumber;

    header.appendChild(badge);
    header.appendChild(label);
    daySection.appendChild(header);

    var items = document.createElement('div');
    items.className = 'timeline__items';

    day.attractions.forEach(function (attr) {
      var item = document.createElement('div');
      item.className = 'timeline__item';

      var nameEl = document.createElement('div');
      nameEl.className = 'timeline__item-name';
      nameEl.textContent = attr.name;

      var meta = document.createElement('div');
      meta.className = 'timeline__item-meta';
      meta.textContent = attr.time + ' \u2022 ' + attr.duration +
        ' ' + trEn('results.minutes', 'min');
      if (attr.notes) {
        meta.textContent += ' \u2022 ' + attr.notes;
      }

      item.appendChild(nameEl);
      item.appendChild(meta);
      items.appendChild(item);
    });

    daySection.appendChild(items);
    container.appendChild(daySection);
  });
}

/**
 * Render the full results map with day-colored markers and routes.
 */
function renderResultsMap() {
  if (!state.itinerary) return;

  var mapContainer = document.getElementById('results-map');
  if (!mapContainer) return;

  var allPoints = [];
  state.itinerary.days.forEach(function (day, dayIdx) {
    day.attractions.forEach(function (attr) {
      allPoints.push({
        lat: attr.lat,
        lon: attr.lon,
        name: attr.name,
        dayIndex: dayIdx,
        dayNumber: day.dayNumber,
      });
    });
  });

  if (allPoints.length === 0) return;

  var center = allPoints[0];
  mapContainer.innerHTML = '';
  var map = window.mapUtils.initMap('results-map', center.lat, center.lon, 13);
  if (!map) return;
  map.invalidateSize();

  state.itinerary.days.forEach(function (day, dayIdx) {
    var color = window.mapUtils.getDayColor(dayIdx);
    var dayPoints = [];

    day.attractions.forEach(function (attr, attrIdx) {
      window.mapUtils.addMarker(
        map, attr.lat, attr.lon,
        '<strong>' + attr.name + '</strong><br>Day ' + day.dayNumber,
        color,
        (attrIdx + 1).toString()
      );
      dayPoints.push({ lat: attr.lat, lon: attr.lon });
    });

    if (dayPoints.length > 1) {
      window.mapUtils.drawRoute(map, dayPoints, color);
    }
  });

  window.mapUtils.fitBounds(map, allPoints);
}

/**
 * Bind the share/copy plan button.
 */
function bindShareButton() {
  var shareBtn = document.getElementById('results-share-btn');
  if (!shareBtn) return;

  shareBtn.onclick = function () {
    var text = generatePlanText();
    window.utils.copyToClipboard(text).then(function () {
      showToast(trEn('results.copied', 'Plan copied to clipboard!'));
    });
  };
}

/**
 * Generate a plain-text version of the itinerary for clipboard.
 * @returns {string}
 */
function generatePlanText() {
  if (!state.itinerary) return '';

  var lines = ['AlignRoute - ' + state.destination, ''];

  state.itinerary.days.forEach(function (day) {
    lines.push('--- Day ' + day.dayNumber + ' ---');
    day.attractions.forEach(function (attr) {
      var line = attr.time + ' | ' + attr.name + ' (' + attr.duration + ' min)';
      if (attr.notes) line += ' - ' + attr.notes;
      lines.push(line);
    });
    lines.push('');
  });

  return lines.join('\n');
}

/**
 * Bind the results tab switcher (called once on init).
 */
function bindResultsTabs() {
  var tabs = document.querySelectorAll('.results__tab');
  tabs.forEach(function (tab) {
    tab.addEventListener('click', function () {
      var target = tab.getAttribute('data-tab');

      tabs.forEach(function (t) { t.classList.remove('results__tab--active'); });
      tab.classList.add('results__tab--active');

      document.querySelectorAll('.results__panel').forEach(function (panel) {
        panel.classList.remove('results__panel--active');
      });

      var targetPanel = document.getElementById('results-panel-' + target);
      if (targetPanel) targetPanel.classList.add('results__panel--active');

      if (target === 'map') {
        setTimeout(function () {
          renderResultsMap();
        }, 80);
      }
    });
  });
}