#==============================================================================
# ■ [몬스터 시스템 03] 그래픽 / 공용 윈도우
#------------------------------------------------------------------------------
#  Graphics/Battlers/ 에 종족 :graphic (없으면 심볼 이름, 예: HWAROONG.png)
#  파일이 있으면 그 그림을, 없으면 타입 색 도형을 자동으로 그립니다.
#==============================================================================

module MonGraphics
  @cache = {}

  def self.type_color(t, alpha = 255)
    c = (t >= 0 ? MonData::TYPE_COLORS[t] : [160, 160, 160])
    return Color.new(c[0], c[1], c[2], alpha)
  end

  # 몬스터 그림
  def self.bitmap(species)
    data = MonData.species(species)
    name = (data[:graphic] || species.to_s)
    begin
      return RPG::Cache.battler(name, 0)
    rescue StandardError
    end
    key = species
    if @cache[key] == nil or @cache[key].disposed?
      @cache[key] = make_placeholder(data)
    end
    return @cache[key]
  end

  # 타원 채우기
  def self.fill_ellipse(bmp, cx, cy, rx, ry, color)
    for dy in -ry..ry
      w = (rx * Math.sqrt(1.0 - (dy.to_f / ry) ** 2)).to_i
      bmp.fill_rect(cx - w, cy + dy, w * 2 + 1, 1, color)
    end
  end

  def self.make_placeholder(data)
    bmp = Bitmap.new(160, 160)
    t1 = data[:types][0]
    t2 = (data[:types][1] || t1)
    dark = type_color(t1)
    dark = Color.new(dark.red * 0.5, dark.green * 0.5, dark.blue * 0.5)
    # 몸통 / 귀 / 눈
    fill_ellipse(bmp, 80, 98, 58, 52, dark)
    fill_ellipse(bmp, 80, 98, 54, 48, type_color(t1))
    fill_ellipse(bmp, 80, 112, 34, 26, type_color(t2))
    fill_ellipse(bmp, 42, 50, 14, 22, dark)
    fill_ellipse(bmp, 118, 50, 14, 22, dark)
    fill_ellipse(bmp, 42, 52, 10, 17, type_color(t1))
    fill_ellipse(bmp, 118, 52, 10, 17, type_color(t1))
    white = Color.new(255, 255, 255)
    black = Color.new(24, 24, 32)
    fill_ellipse(bmp, 60, 84, 11, 13, white)
    fill_ellipse(bmp, 100, 84, 11, 13, white)
    fill_ellipse(bmp, 62, 86, 5, 7, black)
    fill_ellipse(bmp, 98, 86, 5, 7, black)
    bmp.font.size = 18
    bmp.font.color = white
    bmp.draw_text(0, 138, 160, 22, data[:name], 1)
    return bmp
  end

  # 포획구 그림
  def self.ball_bitmap
    if @ball == nil or @ball.disposed?
      @ball = Bitmap.new(24, 24)
      fill_ellipse(@ball, 12, 12, 11, 11, Color.new(24, 24, 24))
      fill_ellipse(@ball, 12, 12, 10, 10, Color.new(240, 240, 240))
      for y in 2..11
        w = (10 * Math.sqrt(1.0 - ((y - 12).to_f / 10) ** 2)).to_i
        @ball.fill_rect(12 - w, y, w * 2 + 1, 1, Color.new(220, 40, 40))
      end
      @ball.fill_rect(1, 11, 22, 2, Color.new(24, 24, 24))
      fill_ellipse(@ball, 12, 12, 3, 3, Color.new(24, 24, 24))
      fill_ellipse(@ball, 12, 12, 2, 2, Color.new(255, 255, 255))
    end
    return @ball
  end

  # 세로 그라데이션 (RGSS1 에는 gradient_fill_rect 가 없음)
  def self.vgradient(bmp, x, y, w, h, c1, c2)
    for i in 0...h
      r = i.to_f / [h - 1, 1].max
      c = Color.new(c1.red + (c2.red - c1.red) * r, c1.green + (c2.green - c1.green) * r,
                    c1.blue + (c2.blue - c1.blue) * r)
      bmp.fill_rect(x, y + i, w, 1, c)
    end
  end

  # 글자 단위로 나눠 폭에 맞게 줄바꿈
  def self.wrap(bitmap, text, width)
    lines = []
    for para in text.split("\n")
      line = ""
      for code in para.unpack("U*")
        ch = [code].pack("U")
        if bitmap.text_size(line + ch).width > width and line != ""
          lines.push(line)
          line = ""
        end
        line += ch
      end
      lines.push(line)
    end
    return lines
  end
end

#==============================================================================
# ■ Window_Base 확장 : 몬스터용 그리기 함수
#==============================================================================
class Window_Base < Window
  def draw_mon_bar(x, y, w, h, rate, color)
    rate = [[rate, 0.0].max, 1.0].min
    self.contents.fill_rect(x, y, w, h, Color.new(32, 32, 40))
    self.contents.fill_rect(x + 1, y + 1, w - 2, h - 2, Color.new(80, 80, 88))
    self.contents.fill_rect(x + 1, y + 1, ((w - 2) * rate).to_i, h - 2, color)
  end

  def mon_hp_color(rate)
    return Color.new(80, 208, 96)  if rate > 0.5
    return Color.new(240, 200, 48) if rate > 0.2
    return Color.new(232, 64, 48)
  end

  def draw_mon_hp_bar(mon, x, y, w, hp = nil)
    hp = mon.hp if hp == nil
    rate = hp.to_f / mon.maxhp
    self.contents.font.color = system_color
    self.contents.font.size = 16
    self.contents.draw_text(x, y - 4, 28, 18, "HP")
    draw_mon_bar(x + 28, y, w - 28, 10, rate, mon_hp_color(rate))
    self.contents.font.size = Font.default_size
  end

  def draw_mon_type(t, x, y)
    self.contents.fill_rect(x, y + 4, 56, 22, MonGraphics.type_color(t))
    self.contents.font.color = Color.new(255, 255, 255)
    self.contents.font.size = 16
    self.contents.draw_text(x, y + 4, 56, 22, MonData.type_name(t), 1)
    self.contents.font.size = Font.default_size
  end

  def draw_mon_text_lines(text, x, y, w, line_h = 28)
    lines = MonGraphics.wrap(self.contents, text, w)
    for i in 0...lines.size
      self.contents.draw_text(x, y + i * line_h, w, line_h, lines[i])
    end
  end
end

#==============================================================================
# ■ Window_MonParty : 파티 목록 (파티 화면 / 전투 중 교체 / 회복약 대상)
#==============================================================================
class Window_MonParty < Window_Selectable
  attr_accessor :mark_index

  def initialize(x, y, list = nil, width = 320)
    super(x, y, width, MonConfig::MAX_PARTY * 32 + 32)
    @list = list
    @mark_index = -1
    self.index = 0
    refresh
  end

  def list; return (@list || $game_party.monsters); end
  def mon;  return list[self.index];                end

  def refresh
    self.contents.dispose if self.contents != nil
    @item_max = list.size
    self.contents = Bitmap.new(width - 32, [@item_max, 1].max * 32)
    for i in 0...@item_max
      draw_item(i)
    end
  end

  def draw_item(i)
    m = list[i]
    y = i * 32
    if i == @mark_index
      self.contents.fill_rect(0, y, contents.width, 32, Color.new(255, 255, 255, 64))
    end
    self.contents.font.color = (m.fainted? ? disabled_color : normal_color)
    bw = contents.width - 164
    self.contents.draw_text(4, y, 104, 32, m.name)
    self.contents.draw_text(108, y, 52, 32, "Lv" + m.level.to_s)
    draw_mon_hp_bar(m, 164, y + 6, bw)
    self.contents.font.size = 14
    self.contents.draw_text(164, y + 14, bw, 18, "#{m.hp}/#{m.maxhp}", 2)
    self.contents.font.size = Font.default_size
  end
end

#==============================================================================
# ■ Window_MonSummary : 몬스터 상세 정보
#==============================================================================
class Window_MonSummary < Window_Base
  def initialize(x, y, w, h)
    super(x, y, w, h)
    self.contents = Bitmap.new(w - 32, h - 32)
    @mon = nil
  end

  def set(mon)
    return if @mon == mon and mon != nil and @last_hp == mon.hp
    @mon = mon
    @last_hp = (mon ? mon.hp : nil)
    refresh
  end

  def refresh
    self.contents.clear
    return if @mon == nil
    m = @mon
    bmp = MonGraphics.bitmap(m.species)
    self.contents.stretch_blt(Rect.new(0, 0, 112, 112), bmp, bmp.rect)
    self.contents.font.color = normal_color
    self.contents.draw_text(124, 0, 200, 32, m.name)
    self.contents.draw_text(124, 28, 200, 32, "Lv " + m.level.to_s)
    for i in 0...m.types.size
      draw_mon_type(m.types[i], 124 + i * 62, 56)
    end
    draw_mon_hp_bar(m, 124, 96, 180)
    self.contents.draw_text(124, 100, 180, 32, "#{m.hp} / #{m.maxhp}", 2)
    y = 136
    labels = ["공격", "방어", "스피드"]
    values = [m.attack, m.defense, m.speed]
    for i in 0...3
      self.contents.font.color = system_color
      self.contents.draw_text(0 + i * 110, y, 60, 32, labels[i])
      self.contents.font.color = normal_color
      self.contents.draw_text(0 + i * 110, y, 96, 32, values[i].to_s, 2)
    end
    y += 32
    self.contents.font.color = system_color
    self.contents.draw_text(0, y, 160, 32, "다음 레벨까지")
    self.contents.font.color = normal_color
    rest = (m.level >= MonConfig::MAX_LEVEL ? 0 : m.next_exp - m.exp)
    self.contents.draw_text(0, y, 316, 32, rest.to_s + " EXP", 2)
    y += 40
    for mv in m.moves
      self.contents.fill_rect(0, y + 6, 6, 20, MonGraphics.type_color(mv.type))
      self.contents.font.color = normal_color
      self.contents.draw_text(12, y, 180, 32, mv.name)
      self.contents.draw_text(170, y, 146, 32, "PP #{mv.pp}/#{mv.max_pp}", 2)
      y += 30
    end
    y = [y, 336].max + 4
    self.contents.font.size = 16
    self.contents.font.color = normal_color
    draw_mon_text_lines(m.data[:desc], 0, y, contents.width, 20)
    self.contents.font.size = Font.default_size
  end
end

#==============================================================================
# ■ Window_MonHelp : 한 줄 안내
#==============================================================================
class Window_MonHelp < Window_Base
  def initialize(x, y, w, h = 64)
    super(x, y, w, h)
    self.contents = Bitmap.new(w - 32, h - 32)
  end

  def set_text(text)
    return if @text == text
    @text = text
    self.contents.clear
    self.contents.font.color = normal_color
    draw_mon_text_lines(text, 0, 0, contents.width, 32)
  end
end
