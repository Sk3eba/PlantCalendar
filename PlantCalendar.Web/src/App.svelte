<script lang="ts">
  import { onMount } from 'svelte'

  type Plant = {
    id: number
    name: string
    wateringFrequencyDays: number
    species: string
    nextWateringDate: string | null
  }

  type PlantDetails = {
    id: number
    name: string
    wateringFrequencyDays: number
    speciesName: string
  }

  type Species = {
    id: number
    name: string
  }

  type WateringReminder = {
    plantId: number
    plantName: string
    species: string
    wateringDate: string
  }

  type CalendarCell = {
    key: string
    day: number | null
    reminders: WateringReminder[]
    isToday: boolean
  }

  let plants = $state<Plant[]>([])
  let species = $state<Species[]>([])
  let name = $state('')
  let wateringFrequencyDays = $state(7)
  let speciesName = $state('')
  let editingId = $state<number | null>(null)
  let error = $state('')
  let isLoading = $state(true)
  let isSaving = $state(false)
  let currentView = $state<'plants' | 'calendar'>('plants')
  let reminders = $state<WateringReminder[]>([])
  let isLoadingCalendar = $state(false)
  let wateringPlantId = $state<number | null>(null)
  let speciesSuggestionsOpen = $state(false)
  let filteredSpecies = $derived.by(() => {
    const query = speciesName.trim().toLocaleLowerCase('pl-PL')

    return species
      .filter((item) =>
        item.name.toLocaleLowerCase('pl-PL').startsWith(query),
      )
      .sort((a, b) => a.name.localeCompare(b.name, 'pl-PL'))
  })
  let now = $state(Date.now())
  let calendarMonth = $state(
    new Date(new Date().getFullYear(), new Date().getMonth(), 1),
  )

  const weekdays = ['Pon', 'Wt', 'Śr', 'Czw', 'Pt', 'Sob', 'Niedz']

  let calendarMonthLabel = $derived(
    new Intl.DateTimeFormat('pl-PL', {
      month: 'long',
      year: 'numeric',
      timeZone: 'Europe/Warsaw',
    }).format(calendarMonth),
  )

  let calendarCells = $derived.by((): CalendarCell[] => {
    const year = calendarMonth.getFullYear()
    const month = calendarMonth.getMonth()
    const firstWeekday = new Date(year, month, 1).getDay()
    const startOffset = (firstWeekday + 6) % 7
    const daysInMonth = new Date(year, month + 1, 0).getDate()
    const todayKey = polandDateKey(new Date(now))

    return Array.from({ length: 42 }, (_, index) => {
      const day = index - startOffset + 1

      if (day < 1 || day > daysInMonth) {
        return {
          key: `empty-${index}`,
          day: null,
          reminders: [],
          isToday: false,
        }
      }

      const dateKey = localDateKey(year, month, day)

      return {
        key: dateKey,
        day,
        reminders: reminders.filter(
          (reminder) =>
            polandDateKey(new Date(reminder.wateringDate)) === dateKey,
        ),
        isToday: dateKey === todayKey,
      }
    })
  })

  function selectSpecies(value: string) {
    speciesName = value
    speciesSuggestionsOpen = false
  }

  function localDateKey(year: number, month: number, day: number) {
    const formattedMonth = String(month + 1).padStart(2, '0')
    const formattedDay = String(day).padStart(2, '0')
    return `${year}-${formattedMonth}-${formattedDay}`
  }

  function polandDateKey(date: Date) {
    const parts = new Intl.DateTimeFormat('en-CA', {
      timeZone: 'Europe/Warsaw',
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }).formatToParts(date)

    const part = (type: string) =>
      parts.find((item) => item.type === type)?.value ?? ''

    return `${part('year')}-${part('month')}-${part('day')}`
  }

  function formatDate(value: string) {
    return new Intl.DateTimeFormat('pl-PL', {
      dateStyle: 'medium',
      timeZone: 'Europe/Warsaw',
    }).format(new Date(value))
  }

  function isWatered(plant: Plant) {
    return (
      plant.nextWateringDate !== null &&
      Date.parse(plant.nextWateringDate) > now
    )
  }

  function messageFrom(error: unknown) {
    return error instanceof Error ? error.message : 'Wystąpił nieznany błąd.'
  }

  async function checkResponse(response: Response) {
    if (!response.ok) {
      throw new Error(`Błąd API: ${response.status} ${response.statusText}`)
    }
  }

  async function loadData() {
    error = ''
    isLoading = true

    try {
      const [plantsResponse, speciesResponse] = await Promise.all([
        fetch('/plants/'),
        fetch('/species/'),
      ])

      await checkResponse(plantsResponse)
      await checkResponse(speciesResponse)

      plants = (await plantsResponse.json()) as Plant[]
      species = (await speciesResponse.json()) as Species[]

    } catch (caught) {
      error = messageFrom(caught)
    } finally {
      isLoading = false
    }
  }

  function resetForm() {
    editingId = null
    name = ''
    wateringFrequencyDays = 7
    speciesName = ''
  }

  async function savePlant(event: SubmitEvent) {
    event.preventDefault()
    error = ''
    isSaving = true

    const payload = {
      name,
      wateringFrequencyDays,
      speciesName,
    }

    try {
      const response = await fetch(
        editingId === null ? '/plants/' : `/plants/${editingId}`,
        {
          method: editingId === null ? 'POST' : 'PUT',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(payload),
        },
      )

      await checkResponse(response)
      resetForm()
      await loadData()
    } catch (caught) {
      error = messageFrom(caught)
    } finally {
      isSaving = false
    }
  }

  async function editPlant(plant: Plant) {
    error = ''

    try {
      const response = await fetch(`/plants/${plant.id}`)
      await checkResponse(response)

      const details = (await response.json()) as PlantDetails
      editingId = details.id
      name = details.name
      wateringFrequencyDays = details.wateringFrequencyDays
      speciesName = details.speciesName
    } catch (caught) {
      error = messageFrom(caught)
    }
  }

  async function deletePlant(plant: Plant) {
    if (!window.confirm(`Usunąć roślinę „${plant.name}”?`)) return

    error = ''

    try {
      const response = await fetch(`/plants/${plant.id}`, { method: 'DELETE' })
      await checkResponse(response)
      await loadData()

      if (editingId === plant.id) resetForm()
    } catch (caught) {
      error = messageFrom(caught)
    }
  }

  async function waterPlant(plant: Plant) {
    error = ''
    wateringPlantId = plant.id

    try {
      const response = await fetch(`/plants/${plant.id}/water`, {
        method: 'POST',
      })

      await checkResponse(response)
      await loadData()
    } catch (caught) {
      error = messageFrom(caught)
    } finally {
      wateringPlantId = null
    }
  }

  async function loadCalendar() {
    error = ''
    isLoadingCalendar = true

    try {
      const response = await fetch('/calendar/watering')
      await checkResponse(response)
      reminders = (await response.json()) as WateringReminder[]
    } catch (caught) {
      error = messageFrom(caught)
    } finally {
      isLoadingCalendar = false
    }
  }

  async function showCalendar() {
    currentView = 'calendar'
    await loadCalendar()
  }

  function changeMonth(amount: number) {
    calendarMonth = new Date(
      calendarMonth.getFullYear(),
      calendarMonth.getMonth() + amount,
      1,
    )
  }

  function showCurrentMonth() {
    const today = new Date()
    calendarMonth = new Date(today.getFullYear(), today.getMonth(), 1)
  }

  onMount(() => {
    void loadData()

    const timer = window.setInterval(() => {
      now = Date.now()
    }, 15_000)

    return () => window.clearInterval(timer)
  })
</script>

<svelte:head>
  <title>Kalendarz roślin</title>
  <meta name="description" content="Lista roślin i kalendarz podlewania" />
</svelte:head>

<main class="page">
  <header>
    <h1>Mój ogród</h1>
  </header>

  <nav class="view-navigation" aria-label="Widoki">
    <button
      type="button"
      class:active={currentView === 'plants'}
      onclick={() => (currentView = 'plants')}
    >
      Rośliny
    </button>
    <button
      type="button"
      class:active={currentView === 'calendar'}
      onclick={showCalendar}
    >
      Kalendarz
    </button>
  </nav>

  {#if error}
    <p class="error" role="alert">{error}</p>
  {/if}

  {#if currentView === 'plants'}
    <section class="panel">
      <h2>{editingId === null ? 'Dodaj roślinę' : 'Edytuj roślinę'}</h2>

      <form onsubmit={savePlant}>
        <label>
          Nazwa rośliny
          <input bind:value={name} maxlength="50" required placeholder="np. Monstera" />
        </label>

        <div class="species-field">
          <label for="species-name">Gatunek</label>

          <div class="species-autocomplete">
            <input
              id="species-name"
              bind:value={speciesName}
              onfocus={() => (speciesSuggestionsOpen = true)}
              oninput={() => (speciesSuggestionsOpen = true)}
              onblur={() => (speciesSuggestionsOpen = false)}
              maxlength="100"
              required
              placeholder="np. monstera dziurawa"
              autocomplete="off"
              aria-controls="species-suggestions"
            />

            {#if speciesSuggestionsOpen && speciesName.trim() && filteredSpecies.length > 0}
              <ul id="species-suggestions" class="species-suggestions">
                {#each filteredSpecies as item (item.id)}
                  <li>
                    <button
                      type="button"
                      onmousedown={(event) => event.preventDefault()}
                      onclick={() => selectSpecies(item.name)}
                    >
                      {item.name}
                    </button>
                  </li>
                {/each}
              </ul>
            {/if}
          </div>
        </div>

        <label>
          Podlewanie co (dni)
          <input
            type="number"
            bind:value={wateringFrequencyDays}
            min="1"
            required
          />
        </label>

        <div class="form-actions">
          <button type="submit" disabled={isSaving}>
            {isSaving
              ? 'Zapisywanie…'
              : editingId === null
                ? 'Dodaj roślinę'
                : 'Zapisz zmiany'}
          </button>

          {#if editingId !== null}
            <button class="secondary" type="button" onclick={resetForm}>
              Anuluj
            </button>
          {/if}
        </div>
      </form>

      {#if species.length === 0 && !isLoading}
        <p class="hint">API nie zwróciło gatunków - bez nich nie można dodać rośliny.</p>
      {/if}
    </section>

    <section class="plants">
      <div class="section-heading">
        <h2>Moje rośliny</h2>
        <span>{plants.length}</span>
      </div>

      {#if isLoading}
        <p class="empty">Ładowanie roślin…</p>
      {:else if plants.length === 0}
        <p class="empty">Lista jest pusta. Dodaj swoją pierwszą roślinę.</p>
      {:else}
        <ul>
          {#each plants as plant (plant.id)}
            <li class="plant-card">
              <div class="plant-icon" aria-hidden="true">🌱</div>
              <div class="plant-info">
                <h3>{plant.name}</h3>
                <p>{plant.species}</p>
                <p class="frequency">Podlewanie co {plant.wateringFrequencyDays} dni</p>
                {#if isWatered(plant)}
                  <p class="watering-status">
                    Następne podlewanie: {formatDate(plant.nextWateringDate!)}
                  </p>
                {/if}
              </div>

              <div class="card-actions">
                <button
                  type="button"
                  class:watering-done={isWatered(plant)}
                  onclick={() => waterPlant(plant)}
                  disabled={wateringPlantId === plant.id || isWatered(plant)}
                >
                  {wateringPlantId === plant.id
                    ? 'Zapisywanie…'
                    : isWatered(plant)
                      ? '✓ Podlano'
                      : 'PODLANO'}
                </button>
                <button
                  class="secondary"
                  type="button"
                  onclick={() => editPlant(plant)}
                >
                  Edytuj
                </button>
                <button
                  class="danger"
                  type="button"
                  onclick={() => deletePlant(plant)}
                >
                  Usuń
                </button>
              </div>
            </li>
          {/each}
        </ul>
      {/if}
    </section>
  {:else}
    <section class="calendar">
      <div class="calendar-toolbar">
        <button
          class="secondary"
          type="button"
          aria-label="Poprzedni miesiąc"
          onclick={() => changeMonth(-1)}
        >
          ‹
        </button>
        <h2>{calendarMonthLabel}</h2>
        <button
          class="secondary"
          type="button"
          aria-label="Następny miesiąc"
          onclick={() => changeMonth(1)}
        >
          ›
        </button>
        <button class="secondary today-button" type="button" onclick={showCurrentMonth}>
          Dziś
        </button>
      </div>

      {#if isLoadingCalendar}
        <p class="empty">Ładowanie kalendarza…</p>
      {:else}
        <div class="calendar-grid" aria-label="Kalendarz podlewania">
          {#each weekdays as weekday (weekday)}
            <div class="calendar-weekday">{weekday}</div>
          {/each}

          {#each calendarCells as cell (cell.key)}
            <div
              class="calendar-cell"
              class:outside-month={cell.day === null}
              class:today={cell.isToday}
            >
              {#if cell.day !== null}
                <span class="calendar-day-number">{cell.day}</span>
                <div class="calendar-events">
                  {#each cell.reminders as reminder (`${reminder.plantId}-${reminder.wateringDate}`)}
                    <span class="calendar-event" title={`${reminder.plantName} — ${reminder.species}`}>
                      {reminder.plantName}
                    </span>
                  {/each}
                </div>
              {/if}
            </div>
          {/each}
        </div>

        {#if reminders.length === 0}
          <p class="hint">Nie ma jeszcze zaplanowanych podlewań. Oznacz roślinę jako podlaną.</p>
        {/if}
      {/if}
    </section>
  {/if}
</main>