(function () {
  var T = {
    vi: {
      nav_game: "Game", nav_story: "Cốt truyện", nav_preview: "Hình ảnh", nav_download: "Download",
      hero_lead: "Chiến thuật theo lượt trên chiến trường 3D. Chỉ huy toàn quân của Noob trong cuộc chiến với Guest.",
      hero_cta: "Download", hero_story: "Xem cốt truyện", hero_plat: "Dành cho Windows và Android",
      game_title: "Game",
      f1_t: "Chiến thuật toàn quân theo lượt", f1_d: "Chọn từng đơn vị, di chuyển, tấn công rồi kết thúc lượt. Mỗi đơn vị có kiểu tấn công riêng.",
      f2_t: "Chiến trường 3D low-poly", f2_d: "Góc nhìn isometric, đơn giản và nhẹ, hướng tới chạy được trên máy cấu hình thấp.",
      f3_t: "Chạm hoặc chuột", f3_d: "Android: cảm ứng và joystick ảo. Windows: chuột và bàn phím.",
      f4_t: "Combat Ability và Morale", f4_d: "Đơn vị mạnh dần qua chiến đấu. Tinh thần ảnh hưởng đến hiệu quả chiến đấu.",
      units_title: "Đơn vị", modes_title: "Chế độ chơi",
      story_title: "Cốt truyện",
      story_note: "Ba phe: Noob, Guest và RBX. Hai chương đầu được giới thiệu bên dưới, các chương sau vẫn còn là bí mật.",
      c1_t: "Chương 1 — Cuộc đại chiến", c1_d: "Guest xâm nhập lãnh thổ Noob. Noob tuyên chiến, mở đầu cuộc đại chiến qua 7 mặt trận. Cứ mỗi 10 lượt, máy bay mở một đợt không kích vào phe địch.",
      c2_t: "Chương 2 — Lạc trong rừng", c2_d: "Guest gần như không còn căn cứ, chỉ còn vài người sống sót. Từ Guest Green House đến White House, hãy tìm và đối đầu Juner, Tổng thống Guest.",
      c3_t: "Chương 3 — ???", c4_t: "Chương 4 — ???",
      prev_title: "Hình ảnh", prev_soon: "Hình ảnh sắp có",
      dl_title: "Download", dl_win_d: "Phiên bản EXE cho máy tính Windows.", dl_and_d: "Phiên bản APK cho điện thoại Android.",
      dl_unsupported: "Thiết bị của bạn chưa được hỗ trợ. NIC-2 hiện dành cho Windows và Android.",
      btn_soon: "Sắp ra mắt", btn_get: "Tải về",
      foot: "NOOBS IN COMBAT-2 — bản web test. Nội dung có thể thay đổi."
    },
    en: {
      nav_game: "Game", nav_story: "Story", nav_preview: "Screens", nav_download: "Download",
      hero_lead: "Turn-based tactics on a 3D battlefield. Command the Noob army in its war against Guest.",
      hero_cta: "Download", hero_story: "Read the story", hero_plat: "For Windows and Android",
      game_title: "Game",
      f1_t: "Whole-army turn-based tactics", f1_d: "Select a unit, move, attack, then end your turn. Each unit has its own attack types.",
      f2_t: "Low-poly 3D battlefield", f2_d: "Isometric view, simple and light, built to run on low-end devices.",
      f3_t: "Touch or mouse", f3_d: "Android: touch and virtual joystick. Windows: mouse and keyboard.",
      f4_t: "Combat Ability and Morale", f4_d: "Units grow stronger through battle. Morale affects how well they fight.",
      units_title: "Units", modes_title: "Game modes",
      story_title: "Story",
      story_note: "Three factions: Noob, Guest and RBX. The first two chapters are introduced below; the rest remain secret.",
      c1_t: "Chapter 1 — The Great War", c1_d: "Guest invades Noob territory. Noob declares war, beginning the great war across 7 fronts. Every 10 turns, aircraft launch an air strike on the enemy.",
      c2_t: "Chapter 2 — Lost in the Forest", c2_d: "Guest has almost no bases left and only a few survivors. From Guest Green House to the White House, find and confront Juner, the Guest President.",
      c3_t: "Chapter 3 — ???", c4_t: "Chapter 4 — ???",
      prev_title: "Screens", prev_soon: "Images coming soon",
      dl_title: "Download", dl_win_d: "EXE build for Windows PCs.", dl_and_d: "APK build for Android phones.",
      dl_unsupported: "Your device is not supported yet. NIC-2 is currently for Windows and Android.",
      btn_soon: "Coming soon", btn_get: "Download",
      foot: "NOOBS IN COMBAT-2 — web test build. Content may change."
    }
  };

  var cfg = window.NIC2_CONFIG || {};
  var lang = "vi";
  try {
    var saved = localStorage.getItem("nic2_lang");
    if (saved === "vi" || saved === "en") lang = saved;
    else if (!/^vi/i.test(navigator.language || "vi")) lang = "en";
  } catch (e) {
    if (!/^vi/i.test(navigator.language || "vi")) lang = "en";
  }

  // blur support fallback (solid dark background)
  try {
    var ok = window.CSS && CSS.supports &&
      (CSS.supports("backdrop-filter", "blur(1px)") || CSS.supports("-webkit-backdrop-filter", "blur(1px)"));
    if (!ok) document.documentElement.classList.add("solid");
  } catch (e) { document.documentElement.classList.add("solid"); }

  function platform() {
    var ua = navigator.userAgent || "";
    if (/android/i.test(ua)) return "android";
    if (/iphone|ipad|ipod/i.test(ua)) return "other";
    if (/windows/i.test(ua)) return "windows";
    return "other"; // Mac, Linux, unknown
  }

  function unlocked(key) {
    var d = cfg[key] || {};
    return d.status === "ready" && !!d.url; // ready without url stays locked
  }

  function setButton(key) {
    var b = document.getElementById("btn-" + key);
    if (!b) return;
    if (unlocked(key)) {
      b.href = cfg[key].url;
      b.setAttribute("download", "");
      b.removeAttribute("aria-disabled");
      b.textContent = T[lang].btn_get;
    } else {
      b.href = "#download";
      b.removeAttribute("download");
      b.setAttribute("aria-disabled", "true");
      b.setAttribute("tabindex", "-1");
      b.textContent = T[lang].btn_soon;
    }
  }

  function render() {
    document.documentElement.lang = lang;
    var els = document.querySelectorAll("[data-i18n]");
    for (var i = 0; i < els.length; i++) {
      var k = els[i].getAttribute("data-i18n");
      if (T[lang][k] != null) els[i].textContent = T[lang][k];
    }
    var v = document.getElementById("ver");
    if (v) v.textContent = (lang === "vi" ? "Bản web test · " : "Web test · ") + (cfg.version || "");
    var bs = document.querySelectorAll(".lang button");
    for (var j = 0; j < bs.length; j++)
      bs[j].setAttribute("aria-pressed", bs[j].getAttribute("data-lang") === lang ? "true" : "false");
    setButton("windows"); setButton("android");
  }

  var p = platform();
  if (p === "other") document.getElementById("devnote").hidden = false;
  else document.getElementById("card-" + p).classList.add("recommended");

  var btns = document.querySelectorAll(".lang button");
  for (var n = 0; n < btns.length; n++) {
    btns[n].addEventListener("click", function () {
      lang = this.getAttribute("data-lang");
      try { localStorage.setItem("nic2_lang", lang); } catch (e) {}
      render();
    });
  }
  render();
})();
