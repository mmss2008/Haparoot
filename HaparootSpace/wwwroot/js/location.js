// Location page: Neshan map + "take me there" links. Settings come from data-* attributes (appsettings "Site").
(function () {
  'use strict';
  var box = document.getElementById('mapBox');
  if (!box) return;

  var lat = parseFloat(box.dataset.lat), lng = parseFloat(box.dataset.lng), zoom = parseInt(box.dataset.zoom, 10) || 16;
  var key = box.dataset.key;
  var placeholder = document.getElementById('mapPlaceholder');

  var neshan = document.getElementById('goNeshan');
  var google = document.getElementById('goGoogle');
  if (neshan) neshan.href = 'https://neshan.org/maps/@' + lat + ',' + lng + ',' + zoom + 'z';
  if (google) google.href = 'https://www.google.com/maps/dir/?api=1&destination=' + lat + ',' + lng + '&travelmode=driving';

  if (!key || typeof L === 'undefined' || !L.Map) return; // placeholder stays visible

  try {
    var map = new L.Map('map', { key: key, maptype: 'dreamy', poi: true, traffic: false, center: [lat, lng], zoom: zoom });
    var icon = L.divIcon({ className: '', html: '<div class="float-pin"><span class="shadow"></span><span class="pin"></span></div>', iconSize: [40, 52], iconAnchor: [20, 36] });
    L.marker([lat, lng], { icon: icon }).addTo(map);
    if (placeholder) placeholder.classList.add('hidden');
    var recenter = document.getElementById('recenter');
    if (recenter) recenter.addEventListener('click', function () { map.setView([lat, lng], zoom, { animate: true }); });
    window.addEventListener('resize', function () { setTimeout(function () { map.invalidateSize(); }, 150); });
  } catch (err) {
    if (placeholder) placeholder.classList.remove('hidden');
  }
})();
