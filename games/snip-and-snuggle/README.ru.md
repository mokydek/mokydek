[← Все игры](../../README.ru.md) · [English](README.md)

# Snip & Snuggle

<a href="https://mokydek.github.io/mokydek/snip-and-snuggle/"><img src="../../assets/play-browser.ru.svg" alt="Играть в браузере" height="44"></a>

![Snip & Snuggle](cover.jpg)

Енот держит груминг-салон. Под каждой лохматой шубой прячется причёска: смойте грязь, высушите, подстригите по форме, выберите цвет и украшение и сделайте фото.

<table>
<tr><td><b>Движок</b></td><td>Unity 6</td></tr>
<tr><td><b>Платформа</b></td><td>Браузер, компьютер и телефон</td></tr>
<tr><td><b>Игроки</b></td><td>1</td></tr>
<tr><td><b>Управление</b></td><td>Мышь и клавиатура или касания</td></tr>
<tr><td><b>Языки</b></td><td>Английский, русский</td></tr>
<tr><td><b>Инструменты</b></td><td>C#, Blender, Claude</td></tr>
<tr><td><b>Версия</b></td><td>1.0.0, декабрь 2026</td></tr>
</table>

## Геймплей

- 16 зверей: от пуделя и ёжика до мамонта и монстра из-под кровати
- Пять шагов: мыть, сушить, стричь, красить, украшать
- 12 украшений: от банта и очков до шляпы мага и антенн
- Помощник, инструменты лучше и красивый интерьер

## Как устроено

- Шерсть состоит из настоящих прядей, до 3127 на одном звере, и у каждой свой прогресс на каждом шаге
- Состояние всех прядей записывается в одну картинку 64 × 128 точек, которую читает шейдер шерсти
- Пряди, их длина до и после стрижки и места для шляп приходят из Blender
- Бот в редакторе играет сам и записывает, сколько занял каждый шаг

## Примеры кода

Эти файлы взяты из проекта без изменений.

- [`Pet.cs`](code/Pet.cs): зверь на столе
- [`Coat.cs`](code/Coat.cs): все пряди зверя в одной модели

## Скриншоты

<table>
<tr>
<td width="50%" valign="top"><img src="screens/wash.jpg" alt="Мытьё"><br><sub>Мытьё</sub></td>
<td width="50%" valign="top"><img src="screens/mammoth.jpg" alt="Стрижка мамонта"><br><sub>Стрижка мамонта</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/hedgehog.jpg" alt="Ёжик"><br><sub>Ёжик</sub></td>
<td width="50%" valign="top"><img src="screens/lion.jpg" alt="Укладка льва"><br><sub>Укладка льва</sub></td>
</tr>
<tr>
<td width="50%" valign="top"><img src="screens/result.jpg" alt="Фото на память"><br><sub>Фото на память</sub></td>
<td width="50%" valign="top"><img src="screens/orders.jpg" alt="Доска записи"><br><sub>Доска записи</sub></td>
</tr>
</table>
