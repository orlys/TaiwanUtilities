// 站內搜尋（ARIA 1.2 combobox）
(() => {
  const box = document.querySelector(".search");

  if (!box) {
    return;
  }

  const input = box.querySelector("input");
  const list = box.querySelector("ul");
  const status = box.querySelector("p");
  const text = box.dataset;
  let entries;
  let request;
  let results = [];
  let active = -1;

  const select = (position) => {
    active = position;

    for (const option of list.querySelectorAll("a")) {
      option.setAttribute("aria-selected", option.id === "search-result-" + position);
    }

    if (position < 0) {
      input.removeAttribute("aria-activedescendant");
    } else {
      input.setAttribute("aria-activedescendant", "search-result-" + position);
      list.children[position].scrollIntoView({ block: "nearest" });
    }
  };

  const toggle = (shown) => {
    list.hidden = !shown;
    input.setAttribute("aria-expanded", shown);
    select(-1);
  };

  // 失敗就清掉 request，下次聚焦或打字再試
  const load = () => {
    request ??= fetch(text.index)
      .then((response) => response.json())
      .then((data) => {
        entries = data;
        search();
      })
      .catch(() => {
        request = null;
      });
  };

  // 頁面標題 > 段落標題 > 內文，最多 10 筆
  const search = () => {
    if (!entries) {
      return load();
    }

    const query = input.value.trim().toLowerCase();
    const ranks = [[], [], []];

    if (query) {
      for (const entry of entries) {
        const rank = [entry.p, entry.h, entry.x].findIndex((field) => field.toLowerCase().includes(query));

        if (rank >= 0) {
          ranks[rank].push(entry);
        }
      }
    }

    results = ranks.flat().slice(0, 10);
    list.replaceChildren(...results.map((entry, position) => {
      const item = document.createElement("li");
      const link = document.createElement("a");
      const title = document.createElement("b");

      // 連結當選項：放在選項裡會是巢狀控制項
      item.setAttribute("role", "none");
      link.id = "search-result-" + position;
      link.setAttribute("role", "option");
      link.href = entry.u;
      link.tabIndex = -1;
      title.textContent = entry.h || entry.p;
      link.append(title, entry.h && " — " + entry.p);
      item.append(link);

      return item;
    }));
    toggle(results.length > 0);
    status.textContent = !query ? "" : results.length === 1 ? text.one : results.length ? text.count.replace("{0}", results.length) : text.none;
  };

  input.addEventListener("focus", load);

  // 點搜尋框重開清單（iOS 點外面後焦點可能還在）
  input.addEventListener("click", search);

  // 選字中不搜尋
  input.addEventListener("input", (event) => {
    if (!event.isComposing) {
      search();
    }
  });
  input.addEventListener("compositionend", search);

  input.addEventListener("keydown", (event) => {
    // 選字中的按鍵屬於輸入法（Safari 確認選字是 keyCode 229）
    if (event.isComposing || event.keyCode === 229 || list.hidden) {
      return;
    }

    if (event.key === "ArrowDown" || event.key === "ArrowUp") {
      event.preventDefault();
      select(event.key === "ArrowDown" ? (active + 1) % results.length : (active > 0 ? active : results.length) - 1);
    } else if (event.key === "Enter" && active >= 0) {
      event.preventDefault();
      list.children[active].firstChild.click();
    } else if (event.key === "Escape") {
      event.preventDefault();
      toggle(false);
    }
  });

  // 同頁結果只捲動，清單要自己關
  list.addEventListener("click", () => toggle(false));

  // 點按或焦點移到外面就關閉；不用 blur（Safari 會點不到結果）
  for (const type of ["pointerdown", "focusin"]) {
    document.addEventListener(type, (event) => {
      if (!box.contains(event.target)) {
        toggle(false);
      }
    });
  }

  box.hidden = false;
})();
