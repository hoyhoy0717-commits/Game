#==============================================================================
# ■ [몬스터 시스템 05] 파티 / 박스(PC) / 스타팅 선택 / 도감 화면
#==============================================================================

#==============================================================================
# ■ Scene_MonParty : 파티 확인 · 순서 바꾸기
#==============================================================================
class Scene_MonParty
  def main
    if $game_party.monsters.empty?
      $game_system.se_play($data_system.buzzer_se)
      $scene = Scene_Map.new
      return
    end
    @list = Window_MonParty.new(0, 0, nil, 280)
    @list.active = true
    @help = Window_MonHelp.new(0, 416, 280)
    @help.set_text("결정: 순서 바꾸기")
    @summary = Window_MonSummary.new(280, 0, 360, 480)
    @spacer = Window_Base.new(0, @list.height, 280, 416 - @list.height)
    Graphics.transition
    loop do
      Graphics.update
      Input.update
      update
      break if $scene != self
    end
    Graphics.freeze
    for w in [@list, @help, @summary, @spacer]
      w.dispose
    end
  end

  def update
    @list.update
    @summary.set(@list.mon)
    if Input.trigger?(Input::B)
      $game_system.se_play($data_system.cancel_se)
      if @list.mark_index >= 0
        @list.mark_index = -1
        @list.refresh
        @help.set_text("결정: 순서 바꾸기")
      else
        $scene = Scene_Map.new
      end
      return
    end
    if Input.trigger?(Input::C)
      $game_system.se_play($data_system.decision_se)
      if @list.mark_index < 0
        @list.mark_index = @list.index
        @help.set_text("어디로 옮길까요?")
      else
        party = $game_party.monsters
        a = @list.mark_index
        b = @list.index
        party[a], party[b] = party[b], party[a]
        @list.mark_index = -1
        @help.set_text("결정: 순서 바꾸기")
      end
      @list.refresh
    end
  end
end

#==============================================================================
# ■ Scene_MonPC : 박스에 맡기기 / 꺼내기
#==============================================================================
class Scene_MonPC
  def main
    @command = Window_Command.new(200, ["꺼낸다", "맡긴다", "그만둔다"])
    @command.x = 0
    @command.y = 0
    @help = Window_MonHelp.new(200, 0, 440)
    @help.set_text("박스에 맡긴 몬스터: " + $game_party.mon_box.size.to_s + "마리")
    @summary = Window_MonSummary.new(280, 64, 360, 416)
    @summary.visible = false
    @list = nil
    @mode = nil
    Graphics.transition
    loop do
      Graphics.update
      Input.update
      update
      break if $scene != self
    end
    Graphics.freeze
    @list.dispose if @list
    @command.dispose
    @help.dispose
    @summary.dispose
  end

  def open_list(mode)
    @mode = mode
    data = (mode == :withdraw ? $game_party.mon_box : $game_party.monsters)
    if data.empty?
      $game_system.se_play($data_system.buzzer_se)
      return
    end
    @list = Window_MonBox.new(0, 64, data)
    @command.active = false
    @summary.visible = true
    @help.set_text(mode == :withdraw ? "누구를 꺼낼까요?" : "누구를 맡길까요?")
  end

  def close_list
    @list.dispose
    @list = nil
    @command.active = true
    @summary.visible = false
    @help.set_text("박스에 맡긴 몬스터: " + $game_party.mon_box.size.to_s + "마리")
  end

  def update
    if @list
      update_list
      return
    end
    @command.update
    if Input.trigger?(Input::B)
      $game_system.se_play($data_system.cancel_se)
      $scene = Scene_Map.new
      return
    end
    if Input.trigger?(Input::C)
      $game_system.se_play($data_system.decision_se)
      case @command.index
      when 0 then open_list(:withdraw)
      when 1 then open_list(:deposit)
      when 2 then $scene = Scene_Map.new
      end
    end
  end

  def update_list
    @list.update
    @summary.set(@list.mon)
    if Input.trigger?(Input::B)
      $game_system.se_play($data_system.cancel_se)
      close_list
      return
    end
    return unless Input.trigger?(Input::C)
    mon = @list.mon
    if @mode == :withdraw
      if $game_party.monsters.size >= MonConfig::MAX_PARTY
        $game_system.se_play($data_system.buzzer_se)
        @help.set_text("파티가 가득 찼습니다!")
        return
      end
      $game_party.mon_box.delete(mon)
      $game_party.monsters.push(mon)
    else
      others = $game_party.monsters.select { |m| m != mon and !m.fainted? }
      if others.empty?
        $game_system.se_play($data_system.buzzer_se)
        @help.set_text("싸울 수 있는 몬스터가 한 마리는 있어야 합니다!")
        return
      end
      $game_party.monsters.delete(mon)
      $game_party.mon_box.push(mon)
    end
    $game_system.se_play($data_system.decision_se)
    close_list
  end
end

class Window_MonBox < Window_Selectable
  def initialize(x, y, data)
    super(x, y, 280, 416)
    @data = data
    self.index = 0
    self.active = true
    refresh
  end

  def mon; return @data[self.index]; end

  def refresh
    self.contents.dispose if self.contents != nil
    @item_max = @data.size
    self.contents = Bitmap.new(width - 32, [@item_max, 1].max * 32)
    for i in 0...@item_max
      m = @data[i]
      self.contents.font.color = normal_color
      self.contents.draw_text(4, i * 32, 160, 32, m.name)
      self.contents.draw_text(160, i * 32, 84, 32, "Lv" + m.level.to_s, 2)
    end
  end
end

#==============================================================================
# ■ Scene_MonStarter : 스타팅 몬스터 고르기
#==============================================================================
class Scene_MonStarter
  POS_X = [140, 320, 500]

  def main
    @back = Sprite.new
    @back.bitmap = Bitmap.new(640, 480)
    MonGraphics.vgradient(@back.bitmap, 0, 0, 640, 480, Color.new(60, 16, 24), Color.new(16, 8, 16))
    for x in POS_X
      MonGraphics.fill_ellipse(@back.bitmap, x, 236, 70, 16, Color.new(255, 255, 255, 40))
    end
    @sprites = []
    for i in 0...3
      s = Sprite.new
      s.bitmap = MonGraphics.bitmap(MonConfig::STARTERS[i])
      s.ox = s.bitmap.width / 2
      s.oy = s.bitmap.height
      s.x = POS_X[i]
      s.y = 240
      @sprites.push(s)
    end
    @info = Window_MonHelp.new(0, 288, 640, 192)
    @index = 0
    @confirm = nil
    @frame = 0
    refresh_info
    Graphics.transition
    loop do
      Graphics.update
      Input.update
      update
      break if $scene != self
    end
    Graphics.freeze
    @confirm.dispose if @confirm
    @info.dispose
    for s in @sprites
      s.dispose
    end
    @back.bitmap.dispose
    @back.dispose
  end

  def refresh_info
    d = MonData.species(MonConfig::STARTERS[@index])
    types = []
    for t in d[:types]
      types.push(MonData.type_name(t))
    end
    @info.set_text(d[:name] + "  [" + types.join("/") + " 타입]\n" + d[:desc] +
                   "\n\n←→: 고르기   결정: 선택")
  end

  def update
    @frame += 1
    for i in 0...3
      sel = (i == @index)
      @sprites[i].opacity = (sel ? 255 : 120)
      @sprites[i].y = 240 - (sel ? (Math.sin(@frame / 8.0).abs * 10).to_i : 0)
    end
    if @confirm
      update_confirm
      return
    end
    if Input.repeat?(Input::RIGHT) or Input.repeat?(Input::LEFT)
      $game_system.se_play($data_system.cursor_se)
      @index = (@index + (Input.repeat?(Input::RIGHT) ? 1 : 2)) % 3
      refresh_info
    end
    if Input.trigger?(Input::C)
      $game_system.se_play($data_system.decision_se)
      name = MonData.species(MonConfig::STARTERS[@index])[:name]
      @info.set_text(MonData.josa(name, "으로", "로") + " 하시겠습니까?")
      @confirm = Window_Command.new(160, ["예", "아니요"])
      @confirm.x = 460
      @confirm.y = 300
      @confirm.z = 200
    end
  end

  def update_confirm
    @confirm.update
    cancel = Input.trigger?(Input::B)
    if Input.trigger?(Input::C) and @confirm.index == 0
      $game_system.se_play($data_system.decision_se)
      Mon.give(MonConfig::STARTERS[@index], MonConfig::STARTER_LEVEL)
      if MonConfig::STARTER_VARIABLE > 0
        $game_variables[MonConfig::STARTER_VARIABLE] = @index + 1
        $game_map.need_refresh = true
      end
      $scene = Scene_Map.new
      return
    end
    if cancel or (Input.trigger?(Input::C) and @confirm.index == 1)
      $game_system.se_play($data_system.cancel_se)
      @confirm.dispose
      @confirm = nil
      refresh_info
    end
  end
end

#==============================================================================
# ■ Scene_MonDex : 도감
#==============================================================================
class Window_MonDexList < Window_Selectable
  def initialize
    super(0, 64, 280, 416)
    @item_max = MonData::DEX_ORDER.size
    self.contents = Bitmap.new(width - 32, @item_max * 32)
    self.index = 0
    self.active = true
    refresh
  end

  def species; return MonData::DEX_ORDER[self.index]; end

  def refresh
    self.contents.clear
    for i in 0...@item_max
      sp = MonData::DEX_ORDER[i]
      seen = $game_party.mon_seen.include?(sp)
      caught = $game_party.mon_caught.include?(sp)
      self.contents.font.color = (seen ? normal_color : disabled_color)
      self.contents.draw_text(4, i * 32, 60, 32, sprintf("%03d", i + 1))
      self.contents.draw_text(60, i * 32, 160, 32, seen ? MonData.species(sp)[:name] : "？？？")
      if caught
        self.contents.blt(220, i * 32 + 4, MonGraphics.ball_bitmap, Rect.new(0, 0, 24, 24))
      end
    end
  end
end

class Window_MonDexInfo < Window_Base
  def initialize
    super(280, 64, 360, 416)
    self.contents = Bitmap.new(width - 32, height - 32)
  end

  def set(sp)
    return if @sp == sp
    @sp = sp
    self.contents.clear
    unless $game_party.mon_seen.include?(sp)
      self.contents.font.color = disabled_color
      self.contents.draw_text(0, 160, contents.width, 32, "아직 만나지 못했다", 1)
      return
    end
    d = MonData.species(sp)
    bmp = MonGraphics.bitmap(sp)
    self.contents.stretch_blt(Rect.new(88, 0, 152, 152), bmp, bmp.rect)
    self.contents.font.color = normal_color
    self.contents.draw_text(0, 156, contents.width, 32, d[:name], 1)
    for i in 0...d[:types].size
      draw_mon_type(d[:types][i], 100 + i * 70 + (d[:types].size == 1 ? 35 : 0), 188)
    end
    if $game_party.mon_caught.include?(sp)
      self.contents.font.size = 18
      draw_mon_text_lines(d[:desc], 0, 232, contents.width, 24)
      self.contents.font.size = Font.default_size
    else
      self.contents.font.color = disabled_color
      self.contents.draw_text(0, 232, contents.width, 32, "잡으면 자세한 정보가 기록된다", 1)
    end
  end
end

class Scene_MonDex
  def main
    @head = Window_MonHelp.new(0, 0, 640)
    @head.set_text("몬스터 도감    발견 " + $game_party.mon_seen.size.to_s +
                   "  /  포획 " + $game_party.mon_caught.size.to_s)
    @list = Window_MonDexList.new
    @info = Window_MonDexInfo.new
    Graphics.transition
    loop do
      Graphics.update
      Input.update
      @list.update
      @info.set(@list.species)
      if Input.trigger?(Input::B)
        $game_system.se_play($data_system.cancel_se)
        $scene = Scene_Map.new
      end
      break if $scene != self
    end
    Graphics.freeze
    @head.dispose
    @list.dispose
    @info.dispose
  end
end
